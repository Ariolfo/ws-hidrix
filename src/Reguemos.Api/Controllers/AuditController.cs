using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reguemos.Application.Common.Models;
using Reguemos.Domain.Entities;
using Reguemos.Infrastructure.Persistence;

namespace Reguemos.Api.Controllers;

/// <summary>Registro de aperturas de la aplicación.</summary>
[ApiController]
[Route("api/v1/audit")]
[Authorize]
public class AuditController : ControllerBase
{
    private readonly ReguemosDbContext _db;

    /// <summary>Inicializa el controlador.</summary>
    public AuditController(ReguemosDbContext db)
    {
        _db = db;
    }

    /// <summary>Guarda cuándo se abrió la app y en qué pantalla.</summary>
    [HttpPost("access")]
    [ProducesResponseType(typeof(ApiResponse<AuditAccessResult>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AuditAccessResult>>> RecordAccess(
        [FromBody] AuditAccessRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(ApiResponse<AuditAccessResult>.Fail("Sesión no válida."));
        }

        var route = (request.Route ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(route))
        {
            route = "/map";
        }

        if (route.Length > 200)
        {
            route = route[..200];
        }

        var row = new RegutbAuditoriaIngreso
        {
            UsuaId = userId,
            AudiFechaUtc = DateTime.UtcNow,
            AudiRuta = route,
            AudiLat = request.Lat,
            AudiLng = request.Lng,
            AudiPlataforma = Trim(request.Platform, 32),
        };
        _db.AuditoriaIngresos.Add(row);
        await _db.SaveChangesAsync(cancellationToken);
        return Ok(ApiResponse<AuditAccessResult>.Ok(new AuditAccessResult { Id = row.AudiId }));
    }

    private static string? Trim(string? value, int max)
    {
        var text = (value ?? string.Empty).Trim();
        if (text.Length == 0)
        {
            return null;
        }

        return text.Length <= max ? text : text[..max];
    }
}

/// <summary>Apertura que reporta la app.</summary>
public sealed class AuditAccessRequest
{
    /// <summary>Ruta de entrada.</summary>
    public string Route { get; set; } = "/map";

    /// <summary>Latitud del dispositivo.</summary>
    public decimal? Lat { get; set; }

    /// <summary>Longitud del dispositivo.</summary>
    public decimal? Lng { get; set; }

    /// <summary>Plataforma.</summary>
    public string? Platform { get; set; }
}

/// <summary>Identificador del registro creado.</summary>
public sealed class AuditAccessResult
{
    /// <summary>Id en RegutbAuditoriaIngreso.</summary>
    public long Id { get; set; }
}
