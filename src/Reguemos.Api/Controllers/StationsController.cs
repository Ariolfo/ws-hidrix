using System.Security.Claims;
using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reguemos.Application.Common.Interfaces;
using Reguemos.Application.Common.Models;
using Reguemos.Application.DTOs;
using Reguemos.Application.Features.Stations.Queries.GetNearbyStations;
using Reguemos.Application.Features.Stations.Queries.GetStationSensors;
using Reguemos.Application.Services;
using Reguemos.Infrastructure.Identity;

namespace Reguemos.Api.Controllers;

/// <summary>
/// Endpoints de estaciones (agrupación por finca / serial).
/// </summary>
[ApiController]
[Route("api/v1/stations")]
[Authorize]
public class StationsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IStationAssignmentService _assignments;

    /// <summary>
    /// Inicializa el controlador.
    /// </summary>
    public StationsController(IMediator mediator, IStationAssignmentService assignments)
    {
        _mediator = mediator;
        _assignments = assignments;
    }

    /// <summary>
    /// Lista estaciones cercanas o el catálogo geolocalizado completo.
    /// El agricultor ve todas; CanConsult marca las que puede abrir.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<StationDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<StationDto>>>> GetNearby(
        [FromQuery] double lat = 0,
        [FromQuery] double lng = 0,
        [FromQuery] double radius = 50,
        [FromQuery] bool includeSensors = false,
        [FromQuery] bool all = false,
        [FromQuery] bool refresh = false,
        CancellationToken cancellationToken = default)
    {
        var isAdmin = User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.SuperUser);
        IReadOnlySet<string>? readingSerials = null;
        if (!isAdmin)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            // El agricultor ve todas las estaciones; solo pide lecturas de las suyas (físico Visualiti).
            var assigned = await _assignments.GetAssignedSerialsForUserAsync(
                userId ?? string.Empty,
                cancellationToken);
            readingSerials = assigned
                .Select(s => SensorCatalog.SplitLogicalId(s).Physical)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        var data = await _mediator.Send(
            new GetNearbyStationsQuery
            {
                Lat = lat,
                Lng = lng,
                Radius = radius,
                IncludeSensors = includeSensors,
                AllGeolocated = all,
                ReadingSerials = readingSerials,
                RefreshLatest = refresh,
            },
            cancellationToken);

        await ApplyConsultFlagsAsync(data, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<StationDto>>.Ok(data));
    }

    /// <summary>
    /// Lista sensores de una estación (fin-... o sn-...).
    /// </summary>
    [HttpGet("{stationId}/sensors")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<SensorDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SensorDto>>>> GetStationSensors(
        string stationId,
        CancellationToken cancellationToken)
    {
        var data = await _mediator.Send(
            new GetStationSensorsQuery { StationId = stationId },
            cancellationToken);
        await ApplyConsultFlagsAsync(data, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<SensorDto>>.Ok(data));
    }

    private async Task ApplyConsultFlagsAsync(
        IReadOnlyList<StationDto> stations,
        CancellationToken cancellationToken)
    {
        var isAdmin = User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.SuperUser);
        if (isAdmin)
        {
            foreach (var station in stations)
            {
                foreach (var sensor in station.Sensors)
                {
                    sensor.CanConsult = true;
                }
            }

            return;
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var assigned = await _assignments.GetAssignedSerialsForUserAsync(
            userId ?? string.Empty,
            cancellationToken);

        foreach (var station in stations)
        {
            foreach (var sensor in station.Sensors)
            {
                var physical = SensorCatalog.SplitLogicalId(sensor.Id).Physical;
                // Exacto lógico; legado físico abre todos los canales hasta migrar.
                sensor.CanConsult = assigned.Contains(sensor.Id) || assigned.Contains(physical);
            }
        }
    }

    private async Task ApplyConsultFlagsAsync(
        IReadOnlyList<SensorDto> sensors,
        CancellationToken cancellationToken)
    {
        var isAdmin = User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.SuperUser);
        if (isAdmin)
        {
            foreach (var sensor in sensors)
            {
                sensor.CanConsult = true;
            }

            return;
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var assigned = await _assignments.GetAssignedSerialsForUserAsync(
            userId ?? string.Empty,
            cancellationToken);

        foreach (var sensor in sensors)
        {
            var physical = SensorCatalog.SplitLogicalId(sensor.Id).Physical;
            sensor.CanConsult = assigned.Contains(sensor.Id) || assigned.Contains(physical);
        }
    }
}
