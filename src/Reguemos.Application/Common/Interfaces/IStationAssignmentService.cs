using Reguemos.Application.DTOs;

namespace Reguemos.Application.Common.Interfaces;

/// <summary>Usuario que consulta o cambia asignaciones de agricultores.</summary>
public sealed record AssignmentCaller(
    string UserId,
    string? Email,
    bool IsPlatformAdmin,
    bool IsSuperUser = false);

/// <summary>
/// Asignación de estaciones Visualiti a proyectos y a agricultores.
/// </summary>
public interface IStationAssignmentService
{
    /// <summary>Proyectos activos para el registro de un agricultor.</summary>
    Task<IReadOnlyList<ProjectOptionDto>> ListOpenProjectsAsync(
        int? countryId,
        CancellationToken cancellationToken = default);

    /// <summary>True si el proyecto está activo y no eliminado.</summary>
    Task<bool> IsProjectOpenAsync(int projectId, CancellationToken cancellationToken = default);

    /// <summary>Lista proyectos. Por defecto solo activos y no eliminados.</summary>
    Task<IReadOnlyList<ProjectDto>> ListProjectsAsync(
        bool includeInactive = false,
        bool includeDeleted = false,
        CancellationToken cancellationToken = default);

    /// <summary>Activa o inactiva un proyecto sin quitar sus estaciones.</summary>
    Task<ProjectDto> SetProjectActiveAsync(
        int projectId,
        bool active,
        CancellationToken cancellationToken = default);

    /// <summary>Crea un proyecto.</summary>
    Task<ProjectDto> CreateProjectAsync(
        UpsertProjectRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Actualiza un proyecto.</summary>
    Task<ProjectDto> UpdateProjectAsync(
        int projectId,
        UpsertProjectRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Marca el proyecto como eliminado durante 30 días, conservando sus estaciones.</summary>
    Task<ProjectDto> DeleteProjectAsync(int projectId, CancellationToken cancellationToken = default);

    /// <summary>Recupera un proyecto dentro del período de 30 días.</summary>
    Task<ProjectDto> RestoreProjectAsync(int projectId, CancellationToken cancellationToken = default);

    /// <summary>Borra de forma definitiva los proyectos cuya eliminación superó 30 días.</summary>
    Task<int> PurgeExpiredProjectsAsync(CancellationToken cancellationToken = default);

    /// <summary>Inventario Visualiti con proyecto asignado (o sin asignar).</summary>
    Task<ProjectStationsOverviewDto> GetProjectStationsOverviewAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Reemplaza las estaciones activas de un proyecto.</summary>
    Task<ProjectDto> SetProjectStationsAsync(
        int projectId,
        SetProjectStationsRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Asigna un serial a un proyecto (lo quita de otro si aplica).</summary>
    Task AssignStationToProjectAsync(
        int projectId,
        string serial,
        CancellationToken cancellationToken = default);

    /// <summary>Quita un serial de un proyecto.</summary>
    Task UnassignStationFromProjectAsync(
        int projectId,
        string serial,
        CancellationToken cancellationToken = default);

    /// <summary>True si es administrador o líder de un proyecto activo.</summary>
    Task<bool> CanViewFarmerAssignmentsAsync(
        AssignmentCaller caller,
        CancellationToken cancellationToken = default);

    /// <summary>Agricultores y estaciones que el usuario puede asignar.</summary>
    Task<FarmerAssignOptionsDto> GetFarmerAssignOptionsAsync(
        AssignmentCaller caller,
        CancellationToken cancellationToken = default);

    /// <summary>Lista asignaciones agricultor–estación según el alcance del usuario.</summary>
    Task<FarmerStationListDto> ListFarmerStationsAsync(
        AssignmentCaller caller,
        CancellationToken cancellationToken = default);

    /// <summary>Asigna estación (+ cultivo si hace falta) a un agricultor.</summary>
    Task<FarmerStationDto> AssignFarmerStationAsync(
        AssignFarmerStationRequest request,
        AssignmentCaller caller,
        CancellationToken cancellationToken = default);

    /// <summary>Quita la asignación agricultor–estación.</summary>
    Task UnassignFarmerStationAsync(
        int assignmentId,
        AssignmentCaller caller,
        CancellationToken cancellationToken = default);

    /// <summary>Seriales lógicos (M###-n) asignados al agricultor; legados físicos también pueden aparecer.</summary>
    Task<IReadOnlySet<string>> GetAssignedSerialsForUserAsync(
        string userId,
        CancellationToken cancellationToken = default);

    /// <summary>True si admin o el usuario tiene el sensor lógico asignado.</summary>
    Task<bool> CanUserConsultSensorAsync(
        string? userId,
        bool isAdmin,
        string sensorId,
        CancellationToken cancellationToken = default);
}
