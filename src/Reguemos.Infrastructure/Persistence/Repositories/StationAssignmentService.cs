using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Reguemos.Application.Common.Interfaces;
using Reguemos.Application.DTOs;
using Reguemos.Application.Services;
using Reguemos.Domain.Entities;
using Reguemos.Infrastructure.Identity;
using Reguemos.Infrastructure.Services;

namespace Reguemos.Infrastructure.Persistence.Repositories;

/// <summary>
/// Asignaciones de estaciones Visualiti a proyectos y agricultores.
/// </summary>
public sealed class StationAssignmentService : IStationAssignmentService
{
    private readonly ReguemosDbContext _db;
    private readonly IVisualitiClient _visualiti;
    private readonly IVisualitiStationInventory _inventory;
    private readonly UserManager<ApplicationUser> _userManager;

    /// <summary>Inicializa el servicio.</summary>
    public StationAssignmentService(
        ReguemosDbContext db,
        IVisualitiClient visualiti,
        IVisualitiStationInventory inventory,
        UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _visualiti = visualiti;
        _inventory = inventory;
        _userManager = userManager;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ProjectDto>> ListProjectsAsync(
        bool includeInactive = false,
        bool includeDeleted = false,
        CancellationToken cancellationToken = default)
    {
        await PurgeExpiredProjectsAsync(cancellationToken);

        var query = _db.Proyectos.AsNoTracking().Include(p => p.Pais).AsQueryable();
        if (!includeDeleted)
        {
            query = query.Where(p => p.ProyFechaEliminacion == null);
        }

        if (!includeInactive)
        {
            query = query.Where(p => p.ProyActivo);
        }

        var projects = await query.OrderBy(p => p.ProyNombre).ToListAsync(cancellationToken);
        var counts = await StationCountsAsync(cancellationToken);
        return projects
            .Select(p => ToProjectDto(
                p,
                counts.GetValueOrDefault(p.ProyId).Active,
                counts.GetValueOrDefault(p.ProyId).Retained))
            .ToList();
    }

    /// <inheritdoc />
    public async Task<ProjectDto> SetProjectActiveAsync(
        int projectId,
        bool active,
        CancellationToken cancellationToken = default)
    {
        var entity = await FindProjectAsync(projectId, cancellationToken);
        if (entity.ProyFechaEliminacion != null)
        {
            throw new InvalidOperationException("Recupere el proyecto antes de cambiar su estado.");
        }

        entity.ProyActivo = active;
        entity.ProyFechaActualizacion = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
        await _db.Entry(entity).Reference(p => p.Pais).LoadAsync(cancellationToken);
        var count = await _db.ProyectoEstaciones.CountAsync(
            e => e.ProyId == projectId && e.PrestActivo,
            cancellationToken);
        return ToProjectDto(entity, count);
    }

    /// <inheritdoc />
    public async Task<ProjectDto> CreateProjectAsync(
        UpsertProjectRequest request,
        CancellationToken cancellationToken = default)
    {
        var name = NormalizeName(request.Name);
        var leader = NormalizeName(request.LeaderName);
        var email = NormalizeEmail(request.LeaderEmail);
        ValidateProjectFields(name, leader, email);
        await ValidateCountryAsync(request.CountryId, cancellationToken);

        var exists = await _db.Proyectos.AsNoTracking()
            .FirstOrDefaultAsync(p => p.ProyNombre == name, cancellationToken);
        if (exists is not null)
        {
            throw new InvalidOperationException(NameClashMessage(name, exists.ProyFechaEliminacion != null));
        }

        var now = DateTime.UtcNow;
        var entity = new RegutbProyecto
        {
            ProyNombre = name,
            ProyDescripcion = NormalizeOptional(request.Description),
            ProyLiderNombre = leader,
            ProyLiderCorreo = email,
            PaisId = request.CountryId,
            ProyActivo = true,
            ProyFechaCreacion = now,
            ProyFechaActualizacion = now,
        };
        _db.Proyectos.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        await _db.Entry(entity).Reference(p => p.Pais).LoadAsync(cancellationToken);
        return ToProjectDto(entity, 0);
    }

    /// <inheritdoc />
    public async Task<ProjectDto> UpdateProjectAsync(
        int projectId,
        UpsertProjectRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await FindProjectAsync(projectId, cancellationToken);
        if (entity.ProyFechaEliminacion != null)
        {
            throw new InvalidOperationException("Recupere el proyecto antes de editarlo.");
        }

        var name = NormalizeName(request.Name);
        var leader = NormalizeName(request.LeaderName);
        var email = NormalizeEmail(request.LeaderEmail);
        ValidateProjectFields(name, leader, email);
        await ValidateCountryAsync(request.CountryId, cancellationToken);

        var clash = await _db.Proyectos.AsNoTracking()
            .FirstOrDefaultAsync(p => p.ProyNombre == name && p.ProyId != projectId, cancellationToken);
        if (clash is not null)
        {
            throw new InvalidOperationException(NameClashMessage(name, clash.ProyFechaEliminacion != null));
        }

        entity.ProyNombre = name;
        entity.ProyDescripcion = NormalizeOptional(request.Description);
        entity.ProyLiderNombre = leader;
        entity.ProyLiderCorreo = email;
        entity.PaisId = request.CountryId;
        entity.ProyFechaActualizacion = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
        await _db.Entry(entity).Reference(p => p.Pais).LoadAsync(cancellationToken);

        var count = await _db.ProyectoEstaciones.CountAsync(
            e => e.ProyId == projectId && e.PrestActivo,
            cancellationToken);
        return ToProjectDto(entity, count);
    }

    /// <inheritdoc />
    public async Task<ProjectDto> DeleteProjectAsync(int projectId, CancellationToken cancellationToken = default)
    {
        var entity = await FindProjectAsync(projectId, cancellationToken);
        if (entity.ProyFechaEliminacion != null)
        {
            throw new InvalidOperationException("El proyecto ya está eliminado.");
        }

        var now = DateTime.UtcNow;
        entity.ProyActivo = false;
        entity.ProyFechaEliminacion = now;
        entity.ProyFechaActualizacion = now;

        var links = await _db.ProyectoEstaciones
            .Where(e => e.ProyId == projectId && e.PrestActivo)
            .ToListAsync(cancellationToken);
        foreach (var link in links)
        {
            link.PrestActivo = false;
            link.PrestRetenido = true;
            link.PrestFechaActualizacion = now;
        }

        await _db.SaveChangesAsync(cancellationToken);
        await _db.Entry(entity).Reference(p => p.Pais).LoadAsync(cancellationToken);
        return ToProjectDto(entity, 0, links.Count);
    }

    /// <inheritdoc />
    public async Task<ProjectDto> RestoreProjectAsync(int projectId, CancellationToken cancellationToken = default)
    {
        var entity = await FindProjectAsync(projectId, cancellationToken);
        if (entity.ProyFechaEliminacion == null)
        {
            throw new InvalidOperationException("El proyecto no está eliminado.");
        }

        if (entity.ProyFechaEliminacion.Value.AddDays(ProjectRetention.Days) <= DateTime.UtcNow)
        {
            await PurgeExpiredProjectsAsync(cancellationToken);
            throw new KeyNotFoundException("El plazo de 30 días venció y el proyecto ya no se puede recuperar.");
        }

        var now = DateTime.UtcNow;
        var retained = await _db.ProyectoEstaciones
            .Where(e => e.ProyId == projectId && e.PrestRetenido)
            .ToListAsync(cancellationToken);
        var serials = retained.Select(e => e.SensNombre).ToList();
        var taken = serials.Count == 0
            ? []
            : await _db.ProyectoEstaciones.AsNoTracking()
                .Where(e => e.PrestActivo && e.ProyId != projectId && serials.Contains(e.SensNombre))
                .Select(e => e.SensNombre)
                .ToListAsync(cancellationToken);
        var takenSet = taken.ToHashSet(StringComparer.OrdinalIgnoreCase);

        var restored = 0;
        foreach (var link in retained)
        {
            link.PrestRetenido = false;
            link.PrestFechaActualizacion = now;
            if (takenSet.Contains(link.SensNombre))
            {
                continue;
            }

            link.PrestActivo = true;
            restored++;
        }

        entity.ProyFechaEliminacion = null;
        entity.ProyActivo = true;
        entity.ProyFechaActualizacion = now;
        await _db.SaveChangesAsync(cancellationToken);
        await _db.Entry(entity).Reference(p => p.Pais).LoadAsync(cancellationToken);
        return ToProjectDto(entity, restored, 0);
    }

    /// <inheritdoc />
    public async Task<int> PurgeExpiredProjectsAsync(CancellationToken cancellationToken = default)
    {
        var cutoff = DateTime.UtcNow.AddDays(-ProjectRetention.Days);
        var expiredIds = await _db.Proyectos
            .Where(p => p.ProyFechaEliminacion != null && p.ProyFechaEliminacion <= cutoff)
            .Select(p => p.ProyId)
            .ToListAsync(cancellationToken);
        if (expiredIds.Count == 0)
        {
            return 0;
        }

        var linkedUsers = await _db.Users
            .Where(u => u.ProyId != null && expiredIds.Contains(u.ProyId.Value))
            .ToListAsync(cancellationToken);
        foreach (var user in linkedUsers)
        {
            user.ProyId = null;
            user.UsuaFechaActualizacion = DateTime.UtcNow;
        }

        var links = await _db.ProyectoEstaciones
            .Where(e => expiredIds.Contains(e.ProyId))
            .ToListAsync(cancellationToken);
        var projects = await _db.Proyectos
            .Where(p => expiredIds.Contains(p.ProyId))
            .ToListAsync(cancellationToken);
        _db.ProyectoEstaciones.RemoveRange(links);
        _db.Proyectos.RemoveRange(projects);
        await _db.SaveChangesAsync(cancellationToken);
        return projects.Count;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ProjectOptionDto>> ListOpenProjectsAsync(
        int? countryId,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Proyectos.AsNoTracking()
            .Where(p => p.ProyActivo && p.ProyFechaEliminacion == null);
        if (countryId is > 0)
        {
            query = query.Where(p => p.PaisId == countryId);
        }

        return await query
            .OrderBy(p => p.ProyNombre)
            .Select(p => new ProjectOptionDto
            {
                Id = p.ProyId,
                Name = p.ProyNombre,
                CountryName = p.Pais != null ? p.Pais.PaisNombre : null,
            })
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> IsProjectOpenAsync(int projectId, CancellationToken cancellationToken = default)
    {
        return await _db.Proyectos.AsNoTracking().AnyAsync(
            p => p.ProyId == projectId && p.ProyActivo && p.ProyFechaEliminacion == null,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ProjectStationsOverviewDto> GetProjectStationsOverviewAsync(
        CancellationToken cancellationToken = default)
    {
        var devices = await _visualiti.GetDevicesAsync(cancellationToken);
        var located = (await _inventory.ListSensorsAsync(cancellationToken))
            .ToDictionary(s => s.Serial, StringComparer.OrdinalIgnoreCase);
        var projects = await _db.Proyectos.AsNoTracking()
            .Include(p => p.Pais)
            .Where(p => p.ProyActivo)
            .OrderBy(p => p.ProyNombre)
            .ToListAsync(cancellationToken);
        var links = await _db.ProyectoEstaciones.AsNoTracking()
            .Where(e => e.PrestActivo && e.Proyecto!.ProyFechaEliminacion == null)
            .ToListAsync(cancellationToken);
        var metas = await _db.SensorMetas.AsNoTracking()
            .Include(m => m.Cultivo)
            .Where(m => m.MetaActivo)
            .ToListAsync(cancellationToken);
        var metaBySerial = metas.ToDictionary(m => m.SensNombre, StringComparer.OrdinalIgnoreCase);
        var projectById = projects.ToDictionary(p => p.ProyId);
        var linkBySerial = links
            .GroupBy(l => l.SensNombre, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var byProject = projects.ToDictionary(
            p => p.ProyId,
            p => new ProjectStationGroupDto
            {
                ProjectId = p.ProyId,
                ProjectName = p.ProyNombre,
                CountryName = p.Pais?.PaisNombre,
                Stations = [],
            });

        var unassigned = new List<ProjectStationDto>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var device in devices.OrderBy(d => d.Serial, StringComparer.OrdinalIgnoreCase))
        {
            located.TryGetValue(device.Serial, out var known);
            metaBySerial.TryGetValue(device.Serial, out var meta);
            var channels = known is not null && known.Canales > 0
                ? known.Canales
                : SensorCatalog.DefaultChannels;

            for (var channel = 1; channel <= channels; channel++)
            {
                var logical = SensorCatalog.LogicalSensorId(device.Serial, channel);
                seen.Add(logical);
                seen.Add(device.Serial);

                // Preferir enlace lógico; legado físico (M317) aplica a todos los canales.
                linkBySerial.TryGetValue(logical, out var link);
                link ??= linkBySerial.GetValueOrDefault(device.Serial);
                RegutbProyecto? project = null;
                if (link is not null)
                {
                    projectById.TryGetValue(link.ProyId, out project);
                }

                var dto = ToProjectStationDto(device, meta, project, known, logical);
                if (project is null)
                {
                    unassigned.Add(dto);
                }
                else if (byProject.TryGetValue(project.ProyId, out var group))
                {
                    group.Stations.Add(dto);
                }
            }
        }

        // Enlaces a seriales que ya no están en Visualiti.
        foreach (var link in links.Where(l => !seen.Contains(l.SensNombre)))
        {
            if (!projectById.TryGetValue(link.ProyId, out var project))
            {
                continue;
            }

            var physical = SensorCatalog.SplitLogicalId(link.SensNombre).Physical;
            metaBySerial.TryGetValue(physical, out var meta);
            located.TryGetValue(physical, out var known);
            byProject[project.ProyId].Stations.Add(new ProjectStationDto
            {
                Serial = link.SensNombre,
                DeviceName = known?.DisplayName,
                CropName = meta?.Cultivo?.CultNombre ?? known?.Cultivo,
                CountryName = known?.Pais ?? project.Pais?.PaisNombre,
                ProjectId = project.ProyId,
                ProjectName = project.ProyNombre,
            });
        }

        return new ProjectStationsOverviewDto
        {
            Projects = byProject.Values
                .OrderBy(p => p.CountryName ?? string.Empty)
                .ThenBy(p => p.ProjectName)
                .ToList(),
            Unassigned = unassigned
                .OrderBy(s => s.CountryName)
                .ThenBy(s => s.Serial)
                .ToList(),
        };
    }

    /// <inheritdoc />
    public async Task<ProjectDto> SetProjectStationsAsync(
        int projectId,
        SetProjectStationsRequest request,
        CancellationToken cancellationToken = default)
    {
        var project = await RequireProjectAsync(projectId, cancellationToken);
        var wanted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in request.Serials ?? [])
        {
            ExpandToLogicalSerials(wanted, raw);
        }

        var now = DateTime.UtcNow;

        // Si un serial está en otro proyecto, se mueve a este.
        var otherLinks = await _db.ProyectoEstaciones
            .Where(e => e.PrestActivo && e.ProyId != projectId && wanted.Contains(e.SensNombre))
            .ToListAsync(cancellationToken);
        foreach (var other in otherLinks)
        {
            other.PrestActivo = false;
            other.PrestFechaActualizacion = now;
        }

        var current = await _db.ProyectoEstaciones
            .Where(e => e.ProyId == projectId)
            .ToListAsync(cancellationToken);

        foreach (var link in current.Where(e => e.PrestActivo && !wanted.Contains(e.SensNombre)))
        {
            link.PrestActivo = false;
            link.PrestFechaActualizacion = now;
        }

        foreach (var serial in wanted)
        {
            var existing = current.FirstOrDefault(e =>
                string.Equals(e.SensNombre, serial, StringComparison.OrdinalIgnoreCase));
            if (existing is null)
            {
                _db.ProyectoEstaciones.Add(new RegutbProyectoEstacion
                {
                    ProyId = projectId,
                    SensNombre = serial,
                    PrestActivo = true,
                    PrestFechaCreacion = now,
                    PrestFechaActualizacion = now,
                });
            }
            else if (!existing.PrestActivo)
            {
                existing.PrestActivo = true;
                existing.PrestFechaActualizacion = now;
            }
        }

        project.ProyFechaActualizacion = now;
        await _db.SaveChangesAsync(cancellationToken);
        return ToProjectDto(project, wanted.Count);
    }

    /// <inheritdoc />
    public async Task AssignStationToProjectAsync(
        int projectId,
        string serial,
        CancellationToken cancellationToken = default)
    {
        await RequireProjectAsync(projectId, cancellationToken);
        var name = NormalizeLogicalSerial(serial);
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Debe indicar el sensor lógico Visualiti (ej. M317-1).");
        }

        await SetProjectStationsAsync(
            projectId,
            new SetProjectStationsRequest
            {
                Serials = await CurrentSerialsPlusAsync(projectId, name, add: true, cancellationToken),
            },
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task UnassignStationFromProjectAsync(
        int projectId,
        string serial,
        CancellationToken cancellationToken = default)
    {
        await RequireProjectAsync(projectId, cancellationToken);
        var name = NormalizeLogicalSerial(serial);
        await SetProjectStationsAsync(
            projectId,
            new SetProjectStationsRequest
            {
                Serials = await CurrentSerialsPlusAsync(projectId, name, add: false, cancellationToken),
            },
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> CanViewFarmerAssignmentsAsync(
        AssignmentCaller caller,
        CancellationToken cancellationToken = default)
    {
        if (caller.IsPlatformAdmin)
        {
            return true;
        }

        var email = await CallerEmailAsync(caller, cancellationToken);
        return await _db.Proyectos.AsNoTracking().AnyAsync(
            p => p.ProyActivo
                && p.ProyFechaEliminacion == null
                && p.ProyLiderCorreo == email,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<FarmerAssignOptionsDto> GetFarmerAssignOptionsAsync(
        AssignmentCaller caller,
        CancellationToken cancellationToken = default)
    {
        var scope = await ResolveLeaderScopeAsync(caller, loadProjectStations: true, cancellationToken);
        EnsureCanView(scope);
        var farmers = await FarmersForScopeAsync(scope, cancellationToken);
        var projectBySerial = await ProjectByPhysicalSerialAsync(cancellationToken);
        var sensors = await _inventory.ListSensorsAsync(cancellationToken);
        var stations = ExpandLogicalAssignable(sensors, projectBySerial)
            .Where(s => scope.Unrestricted || scope.ProjectSerials.Contains(s.Serial))
            .OrderBy(s => s.CountryName)
            .ThenBy(s => s.ProjectName)
            .ThenBy(s => s.Serial)
            .ToList();

        return new FarmerAssignOptionsDto
        {
            Unrestricted = scope.Unrestricted,
            IsLeader = scope.IsLeader,
            CountryNames = scope.CountryNames.OrderBy(n => n).ToList(),
            ProjectNames = scope.ProjectNames.OrderBy(n => n).ToList(),
            Farmers = farmers.Where(f => f.Active).ToList(),
            Stations = stations,
        };
    }

    /// <inheritdoc />
    public async Task<FarmerStationListDto> ListFarmerStationsAsync(
        AssignmentCaller caller,
        CancellationToken cancellationToken = default)
    {
        var rows = await _db.UsuarioEstaciones.AsNoTracking()
            .Include(u => u.Cultivo)
            .Where(u => u.UsestActivo)
            .OrderBy(u => u.SensNombre)
            .ToListAsync(cancellationToken);

        var scope = await ResolveLeaderScopeAsync(caller, loadProjectStations: true, cancellationToken);
        EnsureCanView(scope);
        if (rows.Count == 0)
        {
            return EmptyFarmerList(scope);
        }

        var devices = await _visualiti.GetDevicesAsync(cancellationToken);
        var deviceBySerial = devices.ToDictionary(d => d.Serial, StringComparer.OrdinalIgnoreCase);
        var located = (await _inventory.ListSensorsAsync(cancellationToken))
            .ToDictionary(s => s.Serial, StringComparer.OrdinalIgnoreCase);
        var metas = await _db.SensorMetas.AsNoTracking()
            .Include(m => m.Cultivo)
            .Where(m => m.MetaActivo)
            .ToListAsync(cancellationToken);
        var metaBySerial = metas.ToDictionary(m => m.SensNombre, StringComparer.OrdinalIgnoreCase);
        var projectBySerial = await ProjectByPhysicalSerialAsync(cancellationToken);

        var userIds = rows.Select(r => r.UsuaId).Distinct().ToList();
        var users = await _userManager.Users
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, cancellationToken);
        var farmerProjectIds = users.Values
            .Where(u => u.ProyId != null)
            .Select(u => u.ProyId!.Value)
            .Distinct()
            .ToList();
        var farmerProjects = await _db.Proyectos.AsNoTracking()
            .Where(p => farmerProjectIds.Contains(p.ProyId))
            .ToDictionaryAsync(p => p.ProyId, cancellationToken);

        var result = new List<FarmerStationDto>(rows.Count);
        foreach (var row in rows)
        {
            users.TryGetValue(row.UsuaId, out var user);
            var physical = SensorCatalog.SplitLogicalId(row.SensNombre).Physical;
            deviceBySerial.TryGetValue(physical, out var device);
            metaBySerial.TryGetValue(physical, out var meta);
            located.TryGetValue(physical, out var known);
            projectBySerial.TryGetValue(physical, out var stationProject);
            int? projectId = stationProject.Id > 0 ? stationProject.Id : null;
            string? projectName = stationProject.Id > 0 ? stationProject.Name : null;
            if (projectId is null
                && user?.ProyId is int farmerProyId
                && farmerProjects.TryGetValue(farmerProyId, out var farmerProject))
            {
                projectId = farmerProject.ProyId;
                projectName = farmerProject.ProyNombre;
            }

            var country = known?.Pais;
            if (!scope.Unrestricted
                && !scope.CountryNames.Contains(country ?? string.Empty)
                && !scope.ProjectSerials.Contains(row.SensNombre)
                && !scope.ProjectSerials.Contains(physical)
                && (projectName is null || !scope.ProjectNames.Contains(projectName)))
            {
                continue;
            }

            var visualitiCrop = meta?.Cultivo?.CultNombre
                ?? known?.Cultivo
                ?? VisualitiStationInventory.InferCrop(device?.DeviceName);
            result.Add(new FarmerStationDto
            {
                Id = row.UsestId,
                FarmerId = row.UsuaId,
                FarmerName = user?.UsuaNombre ?? "(usuario)",
                FarmerEmail = user?.Email ?? string.Empty,
                Serial = row.SensNombre,
                DeviceName = string.IsNullOrWhiteSpace(device?.DeviceName) ? null : device!.DeviceName,
                VisualitiCropName = visualitiCrop,
                HasVisualitiCrop = !string.IsNullOrWhiteSpace(visualitiCrop),
                CropId = row.CultId ?? meta?.CultId,
                CropName = row.Cultivo?.CultNombre ?? meta?.Cultivo?.CultNombre ?? visualitiCrop,
                CountryName = country,
                ProjectId = projectId,
                ProjectName = projectName,
                CanManage = scope.Unrestricted
                    || scope.ProjectSerials.Contains(row.SensNombre)
                    || scope.ProjectSerials.Contains(physical),
            });
        }

        return new FarmerStationListDto
        {
            Unrestricted = scope.Unrestricted,
            IsLeader = scope.IsLeader,
            CountryNames = scope.CountryNames.OrderBy(n => n).ToList(),
            ProjectNames = scope.ProjectNames.OrderBy(n => n).ToList(),
            Items = result
                .OrderBy(r => r.CountryName)
                .ThenBy(r => r.ProjectName)
                .ThenBy(r => r.FarmerName)
                .ThenBy(r => r.Serial)
                .ToList(),
        };
    }

    /// <inheritdoc />
    public async Task<FarmerStationDto> AssignFarmerStationAsync(
        AssignFarmerStationRequest request,
        AssignmentCaller caller,
        CancellationToken cancellationToken = default)
    {
        var farmerId = (request.FarmerId ?? string.Empty).Trim();
        var serial = NormalizeLogicalSerial(request.Serial);
        var physical = SensorCatalog.SplitLogicalId(serial).Physical;
        if (string.IsNullOrWhiteSpace(farmerId))
        {
            throw new ArgumentException("Debe indicar el agricultor.");
        }

        if (string.IsNullOrWhiteSpace(serial))
        {
            throw new ArgumentException("Debe indicar el sensor lógico Visualiti (ej. M317-1).");
        }

        var farmer = await _userManager.FindByIdAsync(farmerId)
            ?? throw new KeyNotFoundException("Agricultor no encontrado.");
        if (!await _userManager.IsInRoleAsync(farmer, AppRoles.User))
        {
            throw new ArgumentException("El usuario seleccionado no es agricultor.");
        }

        var scope = await ResolveLeaderScopeAsync(caller, loadProjectStations: true, cancellationToken);
        EnsureCanView(scope);
        if (!scope.Unrestricted)
        {
            var farmerCountryId = await FarmerCountryIdAsync(farmer, cancellationToken);
            if (farmerCountryId is null || !scope.CountryIds.Contains(farmerCountryId.Value))
            {
                throw new ArgumentException("Solo puede asignar agricultores de su país.");
            }

            if (scope.ProjectSerials.Count == 0)
            {
                throw new ArgumentException(
                    "Su proyecto aún no tiene sensores. Asigne sensores al proyecto para poder asignarlos a agricultores.");
            }

            if (!scope.ProjectSerials.Contains(serial) && !scope.ProjectSerials.Contains(physical))
            {
                throw new ArgumentException("Solo puede asignar sensores del proyecto que lidera.");
            }
        }

        var devices = await _visualiti.GetDevicesAsync(cancellationToken);
        var device = devices.FirstOrDefault(d =>
            string.Equals(d.Serial, physical, StringComparison.OrdinalIgnoreCase));

        var meta = await _db.SensorMetas
            .Include(m => m.Cultivo)
            .FirstOrDefaultAsync(m => m.SensNombre == physical && m.MetaActivo, cancellationToken);

        var visualitiCrop = meta?.Cultivo?.CultNombre
            ?? VisualitiStationInventory.InferCrop(device?.DeviceName);
        var hasVisualitiCrop = !string.IsNullOrWhiteSpace(visualitiCrop);

        if (!hasVisualitiCrop && request.CropId is null)
        {
            throw new ArgumentException(
                "Esta estación no trae cultivo desde Visualiti. Debe asignar un cultivo.");
        }

        if (request.CropId is int cropId)
        {
            var cropOk = await _db.Cultivos.AnyAsync(c => c.CultId == cropId && c.CultActivo, cancellationToken);
            if (!cropOk)
            {
                throw new ArgumentException("El cultivo indicado no existe.");
            }
        }

        var now = DateTime.UtcNow;
        var entity = await _db.UsuarioEstaciones
            .Include(u => u.Cultivo)
            .FirstOrDefaultAsync(
                u => u.UsuaId == farmerId && u.SensNombre == serial,
                cancellationToken);

        if (entity is null)
        {
            entity = new RegutbUsuarioEstacion
            {
                UsuaId = farmerId,
                SensNombre = serial,
                UsestActivo = true,
                UsestFechaCreacion = now,
                UsestFechaActualizacion = now,
                CultId = request.CropId,
            };
            _db.UsuarioEstaciones.Add(entity);
        }
        else
        {
            entity.UsestActivo = true;
            entity.CultId = request.CropId ?? entity.CultId;
            entity.UsestFechaActualizacion = now;
        }

        // Si el experto asigna cultivo, también lo deja en metadatos para riego/CC.
        if (request.CropId is int assignedCrop)
        {
            if (meta is null)
            {
                meta = new RegutbSensorMeta
                {
                    SensNombre = physical,
                    CultId = assignedCrop,
                    MetaActivo = true,
                    MetaFechaCreacion = now,
                    MetaFechaActualizacion = now,
                };
                _db.SensorMetas.Add(meta);
            }
            else
            {
                meta.CultId = assignedCrop;
                meta.MetaActivo = true;
                meta.MetaFechaActualizacion = now;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        await _db.Entry(entity).Reference(u => u.Cultivo).LoadAsync(cancellationToken);
        var placed = (await _inventory.ListSensorsAsync(cancellationToken))
            .FirstOrDefault(s => string.Equals(s.Serial, physical, StringComparison.OrdinalIgnoreCase));
        var projectBySerial = await ProjectByPhysicalSerialAsync(cancellationToken);
        projectBySerial.TryGetValue(physical, out var stationProject);

        return new FarmerStationDto
        {
            Id = entity.UsestId,
            FarmerId = farmer.Id,
            FarmerName = farmer.UsuaNombre,
            FarmerEmail = farmer.Email ?? string.Empty,
            Serial = serial,
            DeviceName = string.IsNullOrWhiteSpace(device?.DeviceName) ? null : device!.DeviceName,
            VisualitiCropName = visualitiCrop,
            HasVisualitiCrop = hasVisualitiCrop,
            CropId = entity.CultId ?? meta?.CultId,
            CropName = entity.Cultivo?.CultNombre ?? meta?.Cultivo?.CultNombre ?? visualitiCrop,
            CountryName = placed?.Pais,
            ProjectId = stationProject.Id > 0 ? stationProject.Id : null,
            ProjectName = stationProject.Id > 0 ? stationProject.Name : null,
            CanManage = true,
        };
    }

    /// <inheritdoc />
    public async Task UnassignFarmerStationAsync(
        int assignmentId,
        AssignmentCaller caller,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.UsuarioEstaciones
            .FirstOrDefaultAsync(u => u.UsestId == assignmentId && u.UsestActivo, cancellationToken)
            ?? throw new KeyNotFoundException("Asignación no encontrada.");
        var scope = await ResolveLeaderScopeAsync(caller, loadProjectStations: true, cancellationToken);
        EnsureCanView(scope);
        if (!scope.Unrestricted)
        {
            var physical = SensorCatalog.SplitLogicalId(entity.SensNombre).Physical;
            if (!scope.ProjectSerials.Contains(entity.SensNombre)
                && !scope.ProjectSerials.Contains(physical))
            {
                throw new ArgumentException("Solo puede quitar asignaciones de sensores de su proyecto.");
            }
        }

        entity.UsestActivo = false;
        entity.UsestFechaActualizacion = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlySet<string>> GetAssignedSerialsForUserAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        var serials = await _db.UsuarioEstaciones.AsNoTracking()
            .Where(u => u.UsuaId == userId && u.UsestActivo)
            .Select(u => u.SensNombre)
            .ToListAsync(cancellationToken);
        return serials.ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public async Task<bool> CanUserConsultSensorAsync(
        string? userId,
        bool isAdmin,
        string sensorId,
        CancellationToken cancellationToken = default)
    {
        if (isAdmin)
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        var logical = (sensorId ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(logical))
        {
            return false;
        }

        var physical = SensorCatalog.SplitLogicalId(logical).Physical;
        var assigned = await GetAssignedSerialsForUserAsync(userId, cancellationToken);
        // Exacto lógico; legado físico (M317) aún abre todos los canales hasta migrar.
        return assigned.Contains(logical) || assigned.Contains(physical);
    }

    private async Task<List<string>> CurrentSerialsPlusAsync(
        int projectId,
        string serial,
        bool add,
        CancellationToken cancellationToken)
    {
        var current = await _db.ProyectoEstaciones.AsNoTracking()
            .Where(e => e.ProyId == projectId && e.PrestActivo)
            .Select(e => e.SensNombre)
            .ToListAsync(cancellationToken);
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var existing in current)
        {
            ExpandToLogicalSerials(set, existing);
        }

        if (add)
        {
            ExpandToLogicalSerials(set, serial);
        }
        else
        {
            set.Remove(serial);
        }

        return set.ToList();
    }

    private async Task<RegutbProyecto> RequireProjectAsync(int projectId, CancellationToken cancellationToken)
    {
        return await _db.Proyectos
            .FirstOrDefaultAsync(p => p.ProyId == projectId && p.ProyActivo, cancellationToken)
            ?? throw new KeyNotFoundException($"No existe el proyecto activo {projectId}.");
    }

    private async Task<RegutbProyecto> FindProjectAsync(int projectId, CancellationToken cancellationToken)
    {
        return await _db.Proyectos
            .FirstOrDefaultAsync(p => p.ProyId == projectId, cancellationToken)
            ?? throw new KeyNotFoundException($"No existe el proyecto {projectId}.");
    }

    private async Task ValidateCountryAsync(int countryId, CancellationToken cancellationToken)
    {
        var ok = await _db.Paises.AnyAsync(p => p.PaisId == countryId, cancellationToken);
        if (!ok)
        {
            throw new ArgumentException("El país indicado no existe.");
        }
    }

    private static void ValidateProjectFields(string name, string leader, string email)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("El nombre del proyecto es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(leader))
        {
            throw new ArgumentException("El nombre del líder es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@') || email.Length < 5)
        {
            throw new ArgumentException("El correo del líder no es válido.");
        }
    }

    private static string NormalizeEmail(string? raw) => (raw ?? string.Empty).Trim().ToLowerInvariant();

    private async Task<Dictionary<int, StationLinkCounts>> StationCountsAsync(
        CancellationToken cancellationToken)
    {
        var rows = await _db.ProyectoEstaciones.AsNoTracking()
            .GroupBy(e => e.ProyId)
            .Select(g => new
            {
                ProjectId = g.Key,
                Active = g.Count(e => e.PrestActivo),
                Retained = g.Count(e => e.PrestRetenido),
            })
            .ToListAsync(cancellationToken);
        return rows.ToDictionary(
            x => x.ProjectId,
            x => new StationLinkCounts(x.Active, x.Retained));
    }

    private static string NameClashMessage(string name, bool deleted) =>
        deleted
            ? $"El nombre «{name}» está reservado por un proyecto eliminado. Puede recuperarlo durante {ProjectRetention.Days} días."
            : $"Ya existe el proyecto «{name}».";

    private static ProjectDto ToProjectDto(
        RegutbProyecto p,
        int stationCount,
        int retainedStationCount = 0) => new()
    {
        Id = p.ProyId,
        Name = p.ProyNombre,
        Description = p.ProyDescripcion,
        LeaderName = p.ProyLiderNombre,
        LeaderEmail = p.ProyLiderCorreo,
        CountryId = p.PaisId,
        CountryName = p.Pais?.PaisNombre,
        Active = p.ProyActivo,
        StationCount = stationCount,
        RetainedStationCount = retainedStationCount,
        DeletedAt = p.ProyFechaEliminacion,
        PurgeAt = p.ProyFechaEliminacion?.AddDays(ProjectRetention.Days),
    };

    private static ProjectStationDto ToProjectStationDto(
        VisualitiDevice device,
        RegutbSensorMeta? meta,
        RegutbProyecto? project,
        PhysicalSensor? known,
        string logicalSerial)
    {
        return new ProjectStationDto
        {
            Serial = logicalSerial,
            DeviceName = string.IsNullOrWhiteSpace(device.DeviceName) ? known?.DisplayName : device.DeviceName,
            CropName = meta?.Cultivo?.CultNombre
                ?? known?.Cultivo
                ?? VisualitiStationInventory.InferCrop(device.DeviceName),
            CountryName = known?.Pais ?? project?.Pais?.PaisNombre,
            ProjectId = project?.ProyId,
            ProjectName = project?.ProyNombre,
        };
    }

    private static string NormalizeSerial(string? raw)
    {
        var (physical, _) = SensorCatalog.SplitLogicalId((raw ?? string.Empty).Trim());
        return physical.ToUpperInvariant();
    }

    /// <summary>Exige sensor lógico M###-n (no la estación física sola).</summary>
    private static string NormalizeLogicalSerial(string? raw)
    {
        var trimmed = (raw ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return string.Empty;
        }

        var (physical, channel) = SensorCatalog.SplitLogicalId(trimmed);
        if (channel is null)
        {
            throw new ArgumentException(
                "Debe indicar el sensor lógico (ej. M317-1 o M317-2), no solo la estación física.");
        }

        return SensorCatalog.LogicalSensorId(physical.ToUpperInvariant(), channel.Value);
    }

    private static string NormalizeName(string? raw) => (raw ?? string.Empty).Trim();

    private static string? NormalizeOptional(string? raw)
    {
        var t = (raw ?? string.Empty).Trim();
        return string.IsNullOrWhiteSpace(t) ? null : t;
    }

    /// <summary>
    /// Agrega el sensor al alcance del líder. Un físico legado (M317) abre ambos canales.
    /// </summary>
    private static void AddProjectSerialScope(HashSet<string> set, string? raw)
    {
        ExpandToLogicalSerials(set, raw);
        var physical = NormalizeSerial(raw);
        if (!string.IsNullOrWhiteSpace(physical))
        {
            set.Add(physical);
        }
    }

    /// <summary>Convierte físico legado (M317) o lógico (M317-1) a seriales lógicos persistibles.</summary>
    private static void ExpandToLogicalSerials(HashSet<string> set, string? raw)
    {
        var trimmed = (raw ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return;
        }

        var (physical, channel) = SensorCatalog.SplitLogicalId(trimmed);
        var phys = physical.ToUpperInvariant();
        if (channel is int ch)
        {
            set.Add(SensorCatalog.LogicalSensorId(phys, ch));
            return;
        }

        set.Add(SensorCatalog.LogicalSensorId(phys, 1));
        set.Add(SensorCatalog.LogicalSensorId(phys, 2));
    }

    private static void EnsureCanView(LeaderScope scope)
    {
        if (!scope.Unrestricted && !scope.IsLeader)
        {
            throw new UnauthorizedAccessException(
                "Solo el líder del proyecto o un administrador puede ver estas asignaciones.");
        }
    }

    private static FarmerStationListDto EmptyFarmerList(LeaderScope scope) => new()
    {
        Unrestricted = scope.Unrestricted,
        IsLeader = scope.IsLeader,
        CountryNames = scope.CountryNames.OrderBy(n => n).ToList(),
        ProjectNames = scope.ProjectNames.OrderBy(n => n).ToList(),
        Items = [],
    };

    private static IEnumerable<AssignableStationDto> ExpandLogicalAssignable(
        IEnumerable<PhysicalSensor> sensors,
        IReadOnlyDictionary<string, (int Id, string Name)> projectBySerial)
    {
        foreach (var sensor in sensors)
        {
            projectBySerial.TryGetValue(sensor.Serial, out var project);
            var channels = sensor.Canales > 0 ? sensor.Canales : SensorCatalog.DefaultChannels;
            for (var channel = 1; channel <= channels; channel++)
            {
                yield return new AssignableStationDto
                {
                    Serial = SensorCatalog.LogicalSensorId(sensor.Serial, channel),
                    DeviceName = sensor.DisplayName,
                    CropName = sensor.Cultivo,
                    CountryName = sensor.Pais,
                    ProjectId = project.Id > 0 ? project.Id : null,
                    ProjectName = project.Id > 0 ? project.Name : null,
                };
            }
        }
    }

    /// <summary>Proyecto por serial físico (M317); enlaces lógicos (M317-1) se normalizan.</summary>
    private async Task<Dictionary<string, (int Id, string Name)>> ProjectByPhysicalSerialAsync(
        CancellationToken cancellationToken)
    {
        var rows = await _db.ProyectoEstaciones.AsNoTracking()
            .Where(e => e.PrestActivo
                && e.Proyecto != null
                && e.Proyecto.ProyFechaEliminacion == null)
            .Select(e => new { e.SensNombre, e.ProyId, Name = e.Proyecto!.ProyNombre })
            .ToListAsync(cancellationToken);

        var map = new Dictionary<string, (int Id, string Name)>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows)
        {
            var physical = SensorCatalog.SplitLogicalId(row.SensNombre).Physical;
            if (!map.ContainsKey(physical))
            {
                map[physical] = (row.ProyId, row.Name);
            }
        }

        return map;
    }

    private async Task<string> CallerEmailAsync(AssignmentCaller caller, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(caller.Email))
        {
            return caller.Email.Trim().ToLowerInvariant();
        }

        var user = await _userManager.FindByIdAsync(caller.UserId);
        return (user?.Email ?? string.Empty).Trim().ToLowerInvariant();
    }

    private async Task<LeaderScope> ResolveLeaderScopeAsync(
        AssignmentCaller caller,
        bool loadProjectStations,
        CancellationToken cancellationToken)
    {
        var email = await CallerEmailAsync(caller, cancellationToken);
        var projects = await _db.Proyectos.AsNoTracking()
            .Include(p => p.Pais)
            .Where(p => p.ProyActivo && p.ProyFechaEliminacion == null && p.ProyLiderCorreo == email)
            .ToListAsync(cancellationToken);

        var countryIds = projects
            .Where(p => p.PaisId != null)
            .Select(p => p.PaisId!.Value)
            .ToHashSet();
        var countryNames = projects
            .Select(p => p.Pais?.PaisNombre)
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Select(n => n!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var projectNames = projects
            .Select(p => p.ProyNombre)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var projectSerials = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (loadProjectStations && projects.Count > 0)
        {
            var projectIds = projects.Select(p => p.ProyId).ToList();
            var serials = await _db.ProyectoEstaciones.AsNoTracking()
                .Where(e => e.PrestActivo && projectIds.Contains(e.ProyId))
                .Select(e => e.SensNombre)
                .ToListAsync(cancellationToken);
            foreach (var serial in serials)
            {
                AddProjectSerialScope(projectSerials, serial);
            }
        }

        var isLeader = projects.Count > 0;
        return new LeaderScope(
            isLeader,
            caller.IsSuperUser,
            countryIds,
            countryNames,
            projectNames,
            projectSerials);
    }

    private async Task<List<FarmerUserDto>> FarmersForScopeAsync(
        LeaderScope scope,
        CancellationToken cancellationToken)
    {
        var farmers = await _userManager.GetUsersInRoleAsync(AppRoles.User);
        var countries = await FarmerCountriesAsync(farmers, cancellationToken);
        return farmers
            .OrderBy(u => u.UsuaNombre)
            .ThenBy(u => u.Email)
            .Where(u =>
            {
                if (scope.Unrestricted)
                {
                    return true;
                }

                return countries.TryGetValue(u.Id, out var country)
                    && country.CountryId is int id
                    && scope.CountryIds.Contains(id);
            })
            .Select(u =>
            {
                countries.TryGetValue(u.Id, out var country);
                return new FarmerUserDto
                {
                    Id = u.Id,
                    Name = u.UsuaNombre,
                    Email = u.Email ?? string.Empty,
                    Active = u.UsuaActivo,
                    CountryId = country.CountryId,
                    CountryName = country.CountryName,
                };
            })
            .ToList();
    }

    private async Task<int?> FarmerCountryIdAsync(ApplicationUser farmer, CancellationToken cancellationToken)
    {
        var map = await FarmerCountriesAsync([farmer], cancellationToken);
        return map.TryGetValue(farmer.Id, out var country) ? country.CountryId : null;
    }

    private async Task<Dictionary<string, (int? CountryId, string? CountryName)>> FarmerCountriesAsync(
        IEnumerable<ApplicationUser> farmers,
        CancellationToken cancellationToken)
    {
        var list = farmers.ToList();
        var cityIds = list.Where(f => f.CiuId != null).Select(f => f.CiuId!.Value).Distinct().ToList();
        var cityCountries = await (
            from city in _db.Ciudades.AsNoTracking()
            join department in _db.Departamentos.AsNoTracking() on city.DepoId equals department.DepoId
            join country in _db.Paises.AsNoTracking() on department.PaisId equals country.PaisId
            where cityIds.Contains(city.CiuId)
            select new { city.CiuId, country.PaisId, country.PaisNombre })
            .ToDictionaryAsync(x => x.CiuId, cancellationToken);

        var projectIds = list.Where(f => f.ProyId != null).Select(f => f.ProyId!.Value).Distinct().ToList();
        var projectCountries = await _db.Proyectos.AsNoTracking()
            .Where(p => projectIds.Contains(p.ProyId))
            .Select(p => new { p.ProyId, p.PaisId, Name = p.Pais != null ? p.Pais.PaisNombre : null })
            .ToDictionaryAsync(x => x.ProyId, cancellationToken);

        var result = new Dictionary<string, (int? CountryId, string? CountryName)>();
        foreach (var farmer in list)
        {
            if (farmer.CiuId is int cityId && cityCountries.TryGetValue(cityId, out var cityCountry))
            {
                result[farmer.Id] = (cityCountry.PaisId, cityCountry.PaisNombre);
                continue;
            }

            if (farmer.ProyId is int projectId && projectCountries.TryGetValue(projectId, out var projectCountry))
            {
                result[farmer.Id] = (projectCountry.PaisId, projectCountry.Name);
                continue;
            }

            result[farmer.Id] = (null, null);
        }

        return result;
    }

}

/// <summary>Alcance de un líder de proyecto frente a las asignaciones.</summary>
internal sealed record LeaderScope(
    bool IsLeader,
    bool Unrestricted,
    HashSet<int> CountryIds,
    HashSet<string> CountryNames,
    HashSet<string> ProjectNames,
    HashSet<string> ProjectSerials);

/// <summary>Días que un proyecto eliminado permanece recuperable.</summary>
internal static class ProjectRetention
{
    public const int Days = 30;
}

/// <summary>Conteos de estaciones activas y retenidas de un proyecto.</summary>
internal readonly record struct StationLinkCounts(int Active, int Retained);
