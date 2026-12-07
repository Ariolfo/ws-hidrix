using Microsoft.EntityFrameworkCore;
using Reguemos.Application.Common.Interfaces;
using Reguemos.Application.Services;
using Reguemos.Infrastructure.Persistence;

namespace Reguemos.Infrastructure.Services;

/// <summary>Lee los rectángulos de HidrtbPais y ubica coordenadas.</summary>
public sealed class GeoCountryLocator : IGeoCountryLocator
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static IReadOnlyList<CountryArea> Cache = [];
    private static DateTimeOffset CacheUntil = DateTimeOffset.MinValue;

    private readonly ReguemosDbContext _db;

    /// <summary>Inicializa el localizador.</summary>
    public GeoCountryLocator(ReguemosDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<CountryArea>> ListAreasAsync(CancellationToken cancellationToken = default)
    {
        if (DateTimeOffset.UtcNow < CacheUntil && Cache.Count > 0)
        {
            return Cache;
        }

        await Gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (DateTimeOffset.UtcNow < CacheUntil && Cache.Count > 0)
            {
                return Cache;
            }

            var rows = await _db.Paises.AsNoTracking()
                .Where(p => p.PaisLatMin != null && p.PaisLatMax != null
                    && p.PaisLngMin != null && p.PaisLngMax != null)
                .Select(p => new CountryArea
                {
                    Id = p.PaisId,
                    Name = p.PaisNombre,
                    TimeZoneId = string.IsNullOrWhiteSpace(p.PaisZonaHoraria)
                        ? CountryTimeZoneResolver.ResolveForCountryName(p.PaisNombre)
                        : p.PaisZonaHoraria!,
                    LatMin = (double)p.PaisLatMin!,
                    LatMax = (double)p.PaisLatMax!,
                    LngMin = (double)p.PaisLngMin!,
                    LngMax = (double)p.PaisLngMax!,
                })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            Cache = rows;
            CacheUntil = DateTimeOffset.UtcNow.AddMinutes(10);
            return Cache;
        }
        finally
        {
            Gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task<CountryArea?> LocateAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default)
    {
        var areas = await ListAreasAsync(cancellationToken).ConfigureAwait(false);
        return CountryAreaMatcher.Match(latitude, longitude, areas);
    }
}
