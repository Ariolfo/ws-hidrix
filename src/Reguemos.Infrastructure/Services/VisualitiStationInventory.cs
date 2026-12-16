using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Reguemos.Application.Common.Interfaces;
using Reguemos.Application.Services;
using Reguemos.Domain.Entities;
using Reguemos.Infrastructure.Options;
using Reguemos.Infrastructure.Persistence;

namespace Reguemos.Infrastructure.Services;

/// <summary>
/// Inventario de estaciones desde GET /api/devices, enriquecido con /sensor y /hardware-status.
/// Caché singleton + fallback stale si Visualiti no responde.
/// </summary>
public sealed partial class VisualitiStationInventory : IVisualitiStationInventory
{
    private readonly IVisualitiClient _visualiti;
    private readonly ISensorCatalogService _catalog;
    private readonly IVisualitiMoistureCache _cache;
    private readonly VisualitiOptions _options;
    private readonly IGeoCountryLocator _countries;
    private readonly ReguemosDbContext _db;
    private readonly ILogger<VisualitiStationInventory> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>Inicializa el inventario Visualiti.</summary>
    public VisualitiStationInventory(
        IVisualitiClient visualiti,
        ISensorCatalogService catalog,
        IVisualitiMoistureCache cache,
        IGeoCountryLocator countries,
        ReguemosDbContext db,
        IOptions<VisualitiOptions> options,
        ILogger<VisualitiStationInventory> logger)
    {
        _visualiti = visualiti;
        _catalog = catalog;
        _cache = cache;
        _countries = countries;
        _db = db;
        _options = options.Value;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PhysicalSensor>> ListSensorsAsync(
        CancellationToken cancellationToken = default)
    {
        if (_cache.TryGetInventory(out var fresh, out _, allowStale: false))
        {
            return fresh;
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_cache.TryGetInventory(out fresh, out _, allowStale: false))
            {
                return fresh;
            }

            try
            {
                var built = await BuildInventoryAsync(cancellationToken).ConfigureAwait(false);
                if (built.Count > 0)
                {
                    _cache.SetInventory(built, _options.InventoryCacheTtl, _options.StaleInventoryWindow);
                    return built;
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException
                || !cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(ex, "Error construyendo inventario Visualiti");
            }

            if (_cache.TryGetInventory(out var stale, out var isStale, allowStale: true) &&
                isStale &&
                stale.Count > 0)
            {
                _logger.LogWarning(
                    "Sirviendo inventario Visualiti stale ({Count} sensores; ventana {Window})",
                    stale.Count,
                    _options.StaleInventoryWindow);
                return stale;
            }

            _logger.LogWarning("Visualiti sin inventario; usando metadatos locales RegutbSensorMeta");
            return await _catalog.ListSensorsAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PhysicalSensor>> ListSensorsFreshAsync(
        CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _cache.InvalidateInventory();
            var built = await BuildInventoryAsync(cancellationToken).ConfigureAwait(false);
            if (built.Count > 0)
            {
                _cache.SetInventory(built, _options.InventoryCacheTtl, _options.StaleInventoryWindow);
            }

            return built;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PhysicalSensor>> ListAssignedAsync(
        IReadOnlySet<string> serials,
        bool refresh,
        CancellationToken cancellationToken = default)
    {
        if (serials.Count == 0)
        {
            return [];
        }

        if (!refresh && _cache.TryGetInventory(out var fresh, out _, allowStale: false))
        {
            return fresh
                .Where(s => serials.Contains(s.Serial))
                .ToList();
        }

        var devices = await _visualiti.GetDevicesAsync(cancellationToken).ConfigureAwait(false);
        var selected = devices
            .Where(d => serials.Contains(d.Serial))
            .ToList();
        if (selected.Count == 0)
        {
            return [];
        }

        var localBySerial = (await _catalog.ListSensorsAsync(cancellationToken).ConfigureAwait(false))
            .ToDictionary(s => s.Serial, StringComparer.OrdinalIgnoreCase);
        var areas = await _countries.ListAreasAsync(cancellationToken).ConfigureAwait(false);
        var networks = await _db.Redes.AsNoTracking()
            .Where(r => r.RedVisualitiId != null)
            .ToDictionaryAsync(r => r.RedVisualitiId!.Value, cancellationToken)
            .ConfigureAwait(false);

        var results = new PhysicalSensor[selected.Count];
        var networkHits = new (int NetworkId, int? CountryId)[selected.Count];
        await Parallel.ForEachAsync(
            selected.Select((device, index) => (device, index)),
            new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = cancellationToken },
            async (item, ct) =>
            {
                var (sensor, networkId, countryId) = await BuildOneAsync(
                    item.device, localBySerial, areas, networks, ct).ConfigureAwait(false);
                results[item.index] = sensor;
                networkHits[item.index] = (networkId ?? 0, countryId);
            }).ConfigureAwait(false);

        await SyncNetworksAsync(networkHits, cancellationToken).ConfigureAwait(false);
        return results.Where(s => s is not null).ToList();
    }

    /// <inheritdoc />
    public async Task<PhysicalSensor?> GetSensorAsync(
        string sensorId,
        CancellationToken cancellationToken = default)
    {
        var (physical, _) = SensorCatalog.SplitLogicalId(sensorId);
        var all = await ListSensorsAsync(cancellationToken).ConfigureAwait(false);
        var match = all.FirstOrDefault(s =>
            string.Equals(s.Serial, physical, StringComparison.OrdinalIgnoreCase));
        if (match is not null)
        {
            return match;
        }

        return await _catalog.GetSensorAsync(sensorId, cancellationToken).ConfigureAwait(false);
    }

    private async Task<IReadOnlyList<PhysicalSensor>> BuildInventoryAsync(
        CancellationToken cancellationToken)
    {
        var devices = await _visualiti.GetDevicesAsync(cancellationToken).ConfigureAwait(false);
        if (devices.Count == 0)
        {
            return [];
        }

        var localBySerial = (await _catalog.ListSensorsAsync(cancellationToken).ConfigureAwait(false))
            .ToDictionary(s => s.Serial, StringComparer.OrdinalIgnoreCase);
        var areas = await _countries.ListAreasAsync(cancellationToken).ConfigureAwait(false);
        var networks = await _db.Redes.AsNoTracking()
            .Where(r => r.RedVisualitiId != null)
            .ToDictionaryAsync(r => r.RedVisualitiId!.Value, cancellationToken)
            .ConfigureAwait(false);

        var results = new PhysicalSensor[devices.Count];
        var networkHits = new (int NetworkId, int? CountryId)[devices.Count];
        await Parallel.ForEachAsync(
            devices.Select((device, index) => (device, index)),
            new ParallelOptions { MaxDegreeOfParallelism = 8, CancellationToken = cancellationToken },
            async (item, ct) =>
            {
                var (sensor, networkId, countryId) = await BuildOneAsync(
                    item.device, localBySerial, areas, networks, ct).ConfigureAwait(false);
                results[item.index] = sensor;
                networkHits[item.index] = (networkId ?? 0, countryId);
            }).ConfigureAwait(false);

        await SyncNetworksAsync(networkHits, cancellationToken).ConfigureAwait(false);

        return results
            .Where(s => s is not null)
            .OrderBy(s => s.Serial, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private async Task<(PhysicalSensor Sensor, int? NetworkId, int? CountryId)> BuildOneAsync(
        VisualitiDevice device,
        IReadOnlyDictionary<string, PhysicalSensor> localBySerial,
        IReadOnlyList<CountryArea> areas,
        IReadOnlyDictionary<int, RegutbRed> networks,
        CancellationToken cancellationToken)
    {
        localBySerial.TryGetValue(device.Serial, out var local);

        VisualitiStationSensors? liveSensors = null;
        VisualitiHardwareStatus? hardware = null;
        try
        {
            var sensorsTask = _visualiti.GetStationSensorsAsync(device.StationId, cancellationToken);
            var hardwareTask = _visualiti.GetHardwareStatusAsync(device.StationId, cancellationToken);
            await Task.WhenAll(sensorsTask, hardwareTask).ConfigureAwait(false);
            liveSensors = sensorsTask.Result;
            hardware = hardwareTask.Result;
        }
        catch (Exception ex) when (ex is not OperationCanceledException
            || !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(
                ex,
                "Visualiti no enriqueció la estación {Station} ({Serial}); se usan datos locales",
                device.StationId,
                device.Serial);
        }

        var channelCount = liveSensors?.Channels.Count > 0
            ? liveSensors.Channels.Count
            : local?.Canales ?? SensorCatalog.DefaultChannels;

        var snapshot = VisualitiHardwareDefaults.From(hardware);
        var lat = snapshot.Latitude ?? local?.Latitud;
        var lng = snapshot.Longitude ?? local?.Longitud;
        var cultivo = local?.Cultivo ?? InferCrop(device.DeviceName);
        var country = lat is double la && lng is double lo
            ? CountryAreaMatcher.Match(la, lo, areas)
            : null;
        var timeZoneId = country?.TimeZoneId
            ?? CountryTimeZoneResolver.ResolveForCountryName(country?.Name);

        string redLabel;
        if (hardware?.NetworkId is int networkId && networks.TryGetValue(networkId, out var known))
        {
            redLabel = known.RedNombre;
        }
        else if (hardware?.NetworkId is int pendingId)
        {
            redLabel = $"Red {pendingId}";
        }
        else
        {
            redLabel = local?.Red
                ?? (string.IsNullOrWhiteSpace(device.Origen) ? "Visualiti" : device.Origen);
        }

        var sensor = new PhysicalSensor(
            device.Serial,
            redLabel,
            cultivo,
            local?.Finca,
            country?.Name,
            lat,
            lng,
            channelCount,
            country?.Id,
            timeZoneId,
            string.IsNullOrWhiteSpace(device.DeviceName) ? null : device.DeviceName,
            snapshot.Online,
            snapshot.Connectivity,
            snapshot.HardwareStatus,
            snapshot.HasSnapshot);
        return (sensor, hardware?.NetworkId, country?.Id);
    }

    private async Task SyncNetworksAsync(
        IReadOnlyList<(int NetworkId, int? CountryId)> hits,
        CancellationToken cancellationToken)
    {
        var pending = hits
            .Where(h => h.NetworkId > 0 && h.CountryId is not null)
            .GroupBy(h => h.NetworkId)
            .Select(g => (NetworkId: g.Key, CountryId: g.Select(x => x.CountryId).First(id => id is not null)!.Value))
            .ToList();
        if (pending.Count == 0)
        {
            return;
        }

        var ids = pending.Select(p => p.NetworkId).ToList();
        var existing = await _db.Redes
            .Where(r => r.RedVisualitiId != null && ids.Contains(r.RedVisualitiId.Value))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        var byId = existing.ToDictionary(r => r.RedVisualitiId!.Value);

        foreach (var (networkId, countryId) in pending)
        {
            if (byId.TryGetValue(networkId, out var row))
            {
                if (row.PaisId != countryId)
                {
                    row.PaisId = countryId;
                }

                continue;
            }

            var name = $"Red {networkId}";
            var nameTaken = await _db.Redes.AnyAsync(r => r.RedNombre == name, cancellationToken)
                .ConfigureAwait(false);
            if (nameTaken)
            {
                name = $"Visualiti {networkId}";
            }

            _db.Redes.Add(new RegutbRed
            {
                RedNombre = name,
                PaisId = countryId,
                RedVisualitiId = networkId,
            });
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Infiere cultivo desde name_device Visualiti.</summary>
    public static string? InferCrop(string? deviceName)
    {
        if (string.IsNullOrWhiteSpace(deviceName))
        {
            return null;
        }

        var upper = deviceName.ToUpperInvariant();
        var match = CropTokenRegex().Match(upper);
        if (!match.Success)
        {
            return null;
        }

        return match.Groups[1].Value switch
        {
            "AGUACATE" => "Aguacate",
            "CACAO" => "Cacao",
            "PAPAYA" => "Papaya",
            "LIMA" => "Lima",
            _ => null,
        };
    }

    [GeneratedRegex(@"(?<![A-Z])(AGUACATE|CACAO|PAPAYA|LIMA)(?![A-Z])", RegexOptions.CultureInvariant)]
    private static partial Regex CropTokenRegex();
}
