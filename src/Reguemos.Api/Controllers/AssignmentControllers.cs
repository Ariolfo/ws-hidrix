using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reguemos.Application.Common.Interfaces;
using Reguemos.Application.Common.Models;
using Reguemos.Application.DTOs;
using Reguemos.Infrastructure.Identity;

namespace Reguemos.Api.Controllers;

/// <summary>
/// Proyectos y asignación de estaciones Visualiti (solo Admin / experto).
/// </summary>
[ApiController]
[Route("api/v1/projects")]
[Authorize(Roles = AppRoles.Admin)]
public class ProjectsController : ControllerBase
{
    private readonly IStationAssignmentService _assignments;

    /// <summary>Inicializa el controlador.</summary>
    public ProjectsController(IStationAssignmentService assignments)
    {
        _assignments = assignments;
    }

    /// <summary>Lista proyectos.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ProjectDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ProjectDto>>>> List(
        [FromQuery] bool includeInactive = false,
        [FromQuery] bool includeDeleted = false,
        CancellationToken cancellationToken = default)
    {
        var data = await _assignments.ListProjectsAsync(includeInactive, includeDeleted, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<ProjectDto>>.Ok(data));
    }

    /// <summary>Proyectos activos para el registro público de un agricultor.</summary>
    [HttpGet("options")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ProjectOptionDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ProjectOptionDto>>>> Options(
        [FromQuery] int? countryId,
        CancellationToken cancellationToken)
    {
        var data = await _assignments.ListOpenProjectsAsync(countryId, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<ProjectOptionDto>>.Ok(data));
    }

    /// <summary>Activa o inactiva un proyecto.</summary>
    [HttpPatch("{projectId:int}/active")]
    [ProducesResponseType(typeof(ApiResponse<ProjectDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ProjectDto>>> SetActive(
        int projectId,
        [FromBody] SetProjectActiveRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var data = await _assignments.SetProjectActiveAsync(projectId, request.Active, cancellationToken);
            return Ok(ApiResponse<ProjectDto>.Ok(data, request.Active ? "Proyecto activado" : "Proyecto inactivado"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<ProjectDto>.Fail(ex.Message));
        }
    }

    /// <summary>Inventario Visualiti agrupado por proyecto + sin asignar.</summary>
    [HttpGet("stations-overview")]
    [ProducesResponseType(typeof(ApiResponse<ProjectStationsOverviewDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ProjectStationsOverviewDto>>> Overview(
        CancellationToken cancellationToken)
    {
        var data = await _assignments.GetProjectStationsOverviewAsync(cancellationToken);
        return Ok(ApiResponse<ProjectStationsOverviewDto>.Ok(data));
    }

    /// <summary>Crea un proyecto.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<ProjectDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<ProjectDto>>> Create(
        [FromBody] UpsertProjectRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var data = await _assignments.CreateProjectAsync(request, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, ApiResponse<ProjectDto>.Ok(data, "Proyecto creado"));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<ProjectDto>.Fail(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ApiResponse<ProjectDto>.Fail(ex.Message));
        }
    }

    /// <summary>Actualiza un proyecto.</summary>
    [HttpPut("{projectId:int}")]
    [ProducesResponseType(typeof(ApiResponse<ProjectDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ProjectDto>>> Update(
        int projectId,
        [FromBody] UpsertProjectRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var data = await _assignments.UpdateProjectAsync(projectId, request, cancellationToken);
            return Ok(ApiResponse<ProjectDto>.Ok(data, "Proyecto actualizado"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<ProjectDto>.Fail(ex.Message));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<ProjectDto>.Fail(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ApiResponse<ProjectDto>.Fail(ex.Message));
        }
    }

    /// <summary>Elimina un proyecto de forma recuperable durante 30 días.</summary>
    [HttpDelete("{projectId:int}")]
    [ProducesResponseType(typeof(ApiResponse<ProjectDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ProjectDto>>> Delete(
        int projectId,
        CancellationToken cancellationToken)
    {
        try
        {
            var data = await _assignments.DeleteProjectAsync(projectId, cancellationToken);
            return Ok(ApiResponse<ProjectDto>.Ok(data, "Proyecto eliminado. Puede recuperarlo durante 30 días."));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<ProjectDto>.Fail(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ApiResponse<ProjectDto>.Fail(ex.Message));
        }
    }

    /// <summary>Recupera un proyecto eliminado dentro de los 30 días.</summary>
    [HttpPost("{projectId:int}/restore")]
    [ProducesResponseType(typeof(ApiResponse<ProjectDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ProjectDto>>> Restore(
        int projectId,
        CancellationToken cancellationToken)
    {
        try
        {
            var data = await _assignments.RestoreProjectAsync(projectId, cancellationToken);
            return Ok(ApiResponse<ProjectDto>.Ok(data, "Proyecto recuperado"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<ProjectDto>.Fail(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ApiResponse<ProjectDto>.Fail(ex.Message));
        }
    }

    /// <summary>Reemplaza las estaciones del proyecto.</summary>
    [HttpPut("{projectId:int}/stations")]
    [ProducesResponseType(typeof(ApiResponse<ProjectDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ProjectDto>>> SetStations(
        int projectId,
        [FromBody] SetProjectStationsRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var data = await _assignments.SetProjectStationsAsync(projectId, request, cancellationToken);
            return Ok(ApiResponse<ProjectDto>.Ok(data, "Estaciones del proyecto actualizadas"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<ProjectDto>.Fail(ex.Message));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<ProjectDto>.Fail(ex.Message));
        }
    }

    /// <summary>Asigna un sensor lógico al proyecto.</summary>
    [HttpPost("{projectId:int}/stations/{serial}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object>>> AssignStation(
        int projectId,
        string serial,
        CancellationToken cancellationToken)
    {
        try
        {
            await _assignments.AssignStationToProjectAsync(projectId, serial, cancellationToken);
            return Ok(ApiResponse<object>.Ok(new { ok = true }, "Sensor asignado al proyecto"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<object>.Fail(ex.Message));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<object>.Fail(ex.Message));
        }
    }

    /// <summary>Quita un sensor lógico del proyecto.</summary>
    [HttpDelete("{projectId:int}/stations/{serial}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object>>> UnassignStation(
        int projectId,
        string serial,
        CancellationToken cancellationToken)
    {
        try
        {
            await _assignments.UnassignStationFromProjectAsync(projectId, serial, cancellationToken);
            return Ok(ApiResponse<object>.Ok(new { ok = true }, "Sensor retirado del proyecto"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<object>.Fail(ex.Message));
        }
    }
}

/// <summary>
/// Asignación de estaciones a agricultores (sensores-agricultor).
/// </summary>
[ApiController]
[Route("api/v1/farmer-stations")]
[Authorize]
public class FarmerStationsController : ControllerBase
{
    private readonly IStationAssignmentService _assignments;

    /// <summary>Inicializa el controlador.</summary>
    public FarmerStationsController(IStationAssignmentService assignments)
    {
        _assignments = assignments;
    }

    /// <summary>Agricultores y sensores lógicos que el usuario puede asignar.</summary>
    [HttpGet("options")]
    [ProducesResponseType(typeof(ApiResponse<FarmerAssignOptionsDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<FarmerAssignOptionsDto>>> Options(
        CancellationToken cancellationToken)
    {
        try
        {
            var data = await _assignments.GetFarmerAssignOptionsAsync(Caller(), cancellationToken);
            return Ok(ApiResponse<FarmerAssignOptionsDto>.Ok(data));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse<FarmerAssignOptionsDto>.Fail(ex.Message));
        }
    }

    /// <summary>Lista asignaciones agricultor–sensor lógico.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<FarmerStationListDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<FarmerStationListDto>>> List(
        CancellationToken cancellationToken)
    {
        try
        {
            var data = await _assignments.ListFarmerStationsAsync(Caller(), cancellationToken);
            return Ok(ApiResponse<FarmerStationListDto>.Ok(data));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse<FarmerStationListDto>.Fail(ex.Message));
        }
    }

    /// <summary>Asigna sensor lógico (+ cultivo si falta) a un agricultor.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<FarmerStationDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<FarmerStationDto>>> Assign(
        [FromBody] AssignFarmerStationRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var data = await _assignments.AssignFarmerStationAsync(request, Caller(), cancellationToken);
            return StatusCode(
                StatusCodes.Status201Created,
                ApiResponse<FarmerStationDto>.Ok(data, "Sensor asignado al agricultor"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<FarmerStationDto>.Fail(ex.Message));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<FarmerStationDto>.Fail(ex.Message));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse<FarmerStationDto>.Fail(ex.Message));
        }
    }

    /// <summary>Quita la asignación.</summary>
    [HttpDelete("{assignmentId:int}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<object>>> Unassign(
        int assignmentId,
        CancellationToken cancellationToken)
    {
        try
        {
            await _assignments.UnassignFarmerStationAsync(assignmentId, Caller(), cancellationToken);
            return Ok(ApiResponse<object>.Ok(new { ok = true }, "Asignación eliminada"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<object>.Fail(ex.Message));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<object>.Fail(ex.Message));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse<object>.Fail(ex.Message));
        }
    }

    private AssignmentCaller Caller()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? string.Empty;
        return new AssignmentCaller(
            userId,
            User.FindFirstValue(ClaimTypes.Email),
            User.IsInRole(AppRoles.Admin),
            User.IsInRole(AppRoles.SuperUser));
    }
}

/// <summary>
/// Seriales asignados al usuario autenticado (mapa / consulta).
/// </summary>
[ApiController]
[Route("api/v1/me")]
[Authorize]
public class MeAssignmentsController : ControllerBase
{
    private readonly IStationAssignmentService _assignments;

    /// <summary>Inicializa el controlador.</summary>
    public MeAssignmentsController(IStationAssignmentService assignments)
    {
        _assignments = assignments;
    }

    /// <summary>Seriales Visualiti que el usuario puede consultar.</summary>
    [HttpGet("assigned-serials")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<string>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<string>>>> MySerials(
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (User.IsInRole(AppRoles.Admin))
        {
            return Ok(ApiResponse<IReadOnlyList<string>>.Ok(Array.Empty<string>()));
        }

        var set = await _assignments.GetAssignedSerialsForUserAsync(userId ?? string.Empty, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<string>>.Ok(set.OrderBy(s => s).ToList()));
    }

    /// <summary>Indica si el usuario puede abrir la asignación de agricultores.</summary>
    [HttpGet("farmer-assignment-access")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<bool>>> FarmerAssignmentAccess(
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? string.Empty;
        var caller = new AssignmentCaller(
            userId,
            User.FindFirstValue(ClaimTypes.Email),
            User.IsInRole(AppRoles.Admin),
            User.IsInRole(AppRoles.SuperUser));
        var allowed = await _assignments.CanViewFarmerAssignmentsAsync(caller, cancellationToken);
        return Ok(ApiResponse<bool>.Ok(allowed));
    }
}
