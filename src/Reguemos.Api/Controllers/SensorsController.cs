using System.Security.Claims;
using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reguemos.Application.Common.Interfaces;
using Reguemos.Application.Common.Models;
using Reguemos.Application.DTOs;
using Reguemos.Application.Features.Sensors.Queries.GetSensorDetail;
using Reguemos.Application.Features.Sensors.Queries.GetSensorHistory;
using Reguemos.Application.Features.Sensors.Queries.GetSensorWithHistory;
using Reguemos.Infrastructure.Identity;

namespace Reguemos.Api.Controllers;

/// <summary>
/// Endpoints de sensores e histórico Visualiti.
/// </summary>
[ApiController]
[Route("api/v1/sensors")]
[Authorize]
public class SensorsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IStationAssignmentService _assignments;

    /// <summary>
    /// Inicializa el controlador.
    /// </summary>
    public SensorsController(IMediator mediator, IStationAssignmentService assignments)
    {
        _mediator = mediator;
        _assignments = assignments;
    }

    /// <summary>
    /// Detalle de sensor físico o lógico (M316 / M316-1).
    /// </summary>
    [HttpGet("{sensorId}")]
    [ProducesResponseType(typeof(ApiResponse<SensorDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<SensorDto>>> GetDetail(
        string sensorId,
        CancellationToken cancellationToken)
    {
        if (!await CanConsultAsync(sensorId, cancellationToken))
        {
            return StatusCode(
                StatusCodes.Status403Forbidden,
                ApiResponse<SensorDto>.Fail("No tiene asignación para consultar esta estación."));
        }

        var data = await _mediator.Send(
            new GetSensorDetailQuery { SensorId = sensorId },
            cancellationToken);
        data.CanConsult = true;
        return Ok(ApiResponse<SensorDto>.Ok(data));
    }

    /// <summary>
    /// Detalle + histórico en una sola respuesta (un viaje a Visualiti por rango).
    /// </summary>
    [HttpGet("{sensorId}/with-history")]
    [ProducesResponseType(typeof(ApiResponse<SensorWithHistoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<SensorWithHistoryDto>>> GetWithHistory(
        string sensorId,
        [FromQuery] string range = "7d",
        CancellationToken cancellationToken = default)
    {
        if (!await CanConsultAsync(sensorId, cancellationToken))
        {
            return StatusCode(
                StatusCodes.Status403Forbidden,
                ApiResponse<SensorWithHistoryDto>.Fail(
                    "No tiene asignación para consultar esta estación."));
        }

        var data = await _mediator.Send(
            new GetSensorWithHistoryQuery { SensorId = sensorId, Range = range },
            cancellationToken);
        data.Sensor.CanConsult = true;
        return Ok(ApiResponse<SensorWithHistoryDto>.Ok(data));
    }

    /// <summary>
    /// Histórico de humedad Cont Vol1/Vol2 (sensor_1 / sensor_2).
    /// </summary>
    [HttpGet("{sensorId}/history")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<HistoryPointDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<HistoryPointDto>>>> GetHistory(
        string sensorId,
        [FromQuery] string range = "7d",
        CancellationToken cancellationToken = default)
    {
        if (!await CanConsultAsync(sensorId, cancellationToken))
        {
            return StatusCode(
                StatusCodes.Status403Forbidden,
                ApiResponse<IReadOnlyList<HistoryPointDto>>.Fail(
                    "No tiene asignación para consultar esta estación."));
        }

        var data = await _mediator.Send(
            new GetSensorHistoryQuery { SensorId = sensorId, Range = range },
            cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<HistoryPointDto>>.Ok(data));
    }

    private async Task<bool> CanConsultAsync(string sensorId, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var isAdmin = User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.SuperUser);
        return await _assignments.CanUserConsultSensorAsync(
            userId,
            isAdmin,
            sensorId,
            cancellationToken);
    }
}
