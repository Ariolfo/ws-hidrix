using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Reguemos.Application.Common.Exceptions;
using Reguemos.Application.Common.Interfaces;
using Reguemos.Application.Common.Models;
using Reguemos.Domain.Entities;
using Reguemos.Infrastructure.Identity;
using Reguemos.Infrastructure.Persistence;

namespace Reguemos.Api.Controllers;

/// <summary>
/// Administración de usuarios con rol Admin (solo Admin).
/// </summary>
[ApiController]
[Route("api/v1/admin")]
[Authorize(Roles = AppRoles.Admin)]
public class AdminController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IGeoResolver _geoResolver;
    private readonly IGeoRepository _geo;
    private readonly ReguemosDbContext _db;

    /// <summary>Inicializa el controlador.</summary>
    public AdminController(
        UserManager<ApplicationUser> userManager,
        IGeoResolver geoResolver,
        IGeoRepository geo,
        ReguemosDbContext db)
    {
        _userManager = userManager;
        _geoResolver = geoResolver;
        _geo = geo;
        _db = db;
    }

    /// <summary>Lista usuarios con rol Admin.</summary>
    [HttpGet("admins")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AdminUserDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AdminUserDto>>>> ListAdmins(
        CancellationToken cancellationToken)
    {
        var admins = await _userManager.GetUsersInRoleAsync(AppRoles.Admin);
        var superIds = (await _userManager.GetUsersInRoleAsync(AppRoles.SuperUser))
            .Select(u => u.Id)
            .ToHashSet(StringComparer.Ordinal);
        var projects = await _db.Proyectos.AsNoTracking().ToListAsync(cancellationToken);
        var data = admins
            .OrderBy(u => u.UsuaNombre)
            .Select(u => ToDto(u, projects, superIds.Contains(u.Id)))
            .ToList();
        return Ok(ApiResponse<IReadOnlyList<AdminUserDto>>.Ok(data));
    }

    /// <summary>Obtiene un admin por id.</summary>
    [HttpGet("admins/{userId}")]
    [ProducesResponseType(typeof(ApiResponse<AdminUserDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AdminUserDto>>> GetAdmin(
        string userId,
        CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null || !await _userManager.IsInRoleAsync(user, AppRoles.Admin))
        {
            return NotFound(ApiResponse<AdminUserDto>.Fail("Admin no encontrado."));
        }

        return Ok(ApiResponse<AdminUserDto>.Ok(await ToDtoAsync(user, cancellationToken)));
    }

    /// <summary>Crea un nuevo usuario Admin.</summary>
    [HttpPost("admins")]
    [ProducesResponseType(typeof(ApiResponse<AdminUserDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResponse<AdminUserDto>>> CreateAdmin(
        [FromBody] CreateAdminRequest request,
        CancellationToken cancellationToken)
    {
        var email = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        var name = (request.Name ?? string.Empty).Trim();
        var password = request.Password ?? string.Empty;
        var country = (request.Country ?? string.Empty).Trim();
        var department = (request.Department ?? string.Empty).Trim();
        var city = (request.City ?? string.Empty).Trim();

        if (request.ProjectId <= 0)
        {
            return BadRequest(ApiResponse<AdminUserDto>.Fail("Debe asignar un proyecto."));
        }

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(password))
        {
            return BadRequest(ApiResponse<AdminUserDto>.Fail("Nombre, correo y contraseña son obligatorios."));
        }

        if (string.IsNullOrWhiteSpace(country) || string.IsNullOrWhiteSpace(department) || string.IsNullOrWhiteSpace(city))
        {
            return BadRequest(ApiResponse<AdminUserDto>.Fail("País, departamento y ciudad son obligatorios."));
        }

        if (password.Length < 8)
        {
            return BadRequest(ApiResponse<AdminUserDto>.Fail("La contraseña debe tener al menos 8 caracteres."));
        }

        ResolvedLocation location;
        try
        {
            location = await _geoResolver.ResolveAsync(country, department, city, cancellationToken);
        }
        catch (AppException ex)
        {
            return BadRequest(ApiResponse<AdminUserDto>.Fail(ex.Message));
        }

        var existing = await _userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            if (await _userManager.IsInRoleAsync(existing, AppRoles.Admin))
            {
                return Conflict(ApiResponse<AdminUserDto>.Fail("Ya existe un admin con ese correo."));
            }

            // Promueve usuario existente a Admin y reactiva.
            existing.UsuaActivo = true;
            existing.UsuaFechaActualizacion = DateTime.UtcNow;
            existing.CiuId = location.CiuId;
            if (!string.IsNullOrWhiteSpace(name))
            {
                existing.UsuaNombre = name;
            }

            var update = await _userManager.UpdateAsync(existing);
            if (!update.Succeeded)
            {
                return BadRequest(ApiResponse<AdminUserDto>.Fail(string.Join("; ", update.Errors.Select(e => e.Description))));
            }

            if (!string.IsNullOrWhiteSpace(password))
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(existing);
                var pwdResult = await _userManager.ResetPasswordAsync(existing, token, password);
                if (!pwdResult.Succeeded)
                {
                    return BadRequest(ApiResponse<AdminUserDto>.Fail(string.Join("; ", pwdResult.Errors.Select(e => e.Description))));
                }
            }

            await _userManager.AddToRoleAsync(existing, AppRoles.Admin);
            var promoted = await ApplyProjectAsync(
                existing, request.ProjectId, request.ProjectLeader, allowWithoutProject: false, cancellationToken);
            if (promoted is not null)
            {
                return BadRequest(ApiResponse<AdminUserDto>.Fail(promoted));
            }

            return StatusCode(
                StatusCodes.Status201Created,
                ApiResponse<AdminUserDto>.Ok(await ToDtoAsync(existing, cancellationToken), "Admin creado"));
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            UsuaNombre = name,
            CiuId = location.CiuId,
            UsuaActivo = true,
            UsuaFechaRegistro = DateTime.UtcNow,
            UsuaFechaCreacion = DateTime.UtcNow,
            UsuaFechaActualizacion = DateTime.UtcNow,
        };

        var create = await _userManager.CreateAsync(user, password);
        if (!create.Succeeded)
        {
            return BadRequest(ApiResponse<AdminUserDto>.Fail(string.Join("; ", create.Errors.Select(e => e.Description))));
        }

        await _userManager.AddToRoleAsync(user, AppRoles.Admin);
        var assigned = await ApplyProjectAsync(
            user, request.ProjectId, request.ProjectLeader, allowWithoutProject: false, cancellationToken);
        if (assigned is not null)
        {
            await _userManager.DeleteAsync(user);
            return BadRequest(ApiResponse<AdminUserDto>.Fail(assigned));
        }

        return StatusCode(
            StatusCodes.Status201Created,
            ApiResponse<AdminUserDto>.Ok(await ToDtoAsync(user, cancellationToken), "Admin creado"));
    }

    /// <summary>Actualiza datos básicos de un admin.</summary>
    [HttpPut("admins/{userId}")]
    [ProducesResponseType(typeof(ApiResponse<AdminUserDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AdminUserDto>>> UpdateAdmin(
        string userId,
        [FromBody] UpdateAdminRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null || !await _userManager.IsInRoleAsync(user, AppRoles.Admin))
        {
            return NotFound(ApiResponse<AdminUserDto>.Fail("Admin no encontrado."));
        }

        var name = (request.Name ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest(ApiResponse<AdminUserDto>.Fail("El nombre es obligatorio."));
        }

        var isSuper = await _userManager.IsInRoleAsync(user, AppRoles.SuperUser);
        if (!isSuper && request.ProjectId is not > 0)
        {
            return BadRequest(ApiResponse<AdminUserDto>.Fail("Debe asignar un proyecto."));
        }

        user.UsuaNombre = name;
        user.UsuaFechaActualizacion = DateTime.UtcNow;
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return BadRequest(ApiResponse<AdminUserDto>.Fail(string.Join("; ", result.Errors.Select(e => e.Description))));
        }

        var assigned = await ApplyProjectAsync(
            user, request.ProjectId, request.ProjectLeader, allowWithoutProject: isSuper, cancellationToken);
        if (assigned is not null)
        {
            return BadRequest(ApiResponse<AdminUserDto>.Fail(assigned));
        }

        return Ok(ApiResponse<AdminUserDto>.Ok(await ToDtoAsync(user, cancellationToken), "Admin actualizado"));
    }

    /// <summary>Activa o inactiva un admin.</summary>
    [HttpPut("admins/{userId}/active")]
    [ProducesResponseType(typeof(ApiResponse<AdminUserDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AdminUserDto>>> SetActive(
        string userId,
        [FromBody] SetAdminActiveRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null || !await _userManager.IsInRoleAsync(user, AppRoles.Admin))
        {
            return NotFound(ApiResponse<AdminUserDto>.Fail("Admin no encontrado."));
        }

        var currentId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!request.Active && string.Equals(user.Id, currentId, StringComparison.Ordinal))
        {
            return BadRequest(ApiResponse<AdminUserDto>.Fail("No puedes inactivar tu propia cuenta."));
        }

        if (!request.Active)
        {
            var activeAdmins = (await _userManager.GetUsersInRoleAsync(AppRoles.Admin))
                .Count(u => u.UsuaActivo && u.Id != user.Id);
            if (activeAdmins < 1)
            {
                return BadRequest(ApiResponse<AdminUserDto>.Fail("Debe quedar al menos un admin activo."));
            }
        }

        user.UsuaActivo = request.Active;
        user.UsuaFechaActualizacion = DateTime.UtcNow;
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return BadRequest(ApiResponse<AdminUserDto>.Fail(string.Join("; ", result.Errors.Select(e => e.Description))));
        }

        var msg = request.Active ? "Admin activado" : "Admin inactivado";
        return Ok(ApiResponse<AdminUserDto>.Ok(await ToDtoAsync(user, cancellationToken), msg));
    }

    /// <summary>Elimina un admin (borra el usuario).</summary>
    [HttpDelete("admins/{userId}")]
    [ProducesResponseType(typeof(ApiResponse<AdminActionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AdminActionDto>>> DeleteAdmin(
        string userId,
        CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null || !await _userManager.IsInRoleAsync(user, AppRoles.Admin))
        {
            return NotFound(ApiResponse<AdminActionDto>.Fail("Admin no encontrado."));
        }

        var currentId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (string.Equals(user.Id, currentId, StringComparison.Ordinal))
        {
            return BadRequest(ApiResponse<AdminActionDto>.Fail("No puedes eliminar tu propia cuenta."));
        }

        var otherAdmins = (await _userManager.GetUsersInRoleAsync(AppRoles.Admin))
            .Count(u => u.Id != user.Id);
        if (otherAdmins < 1)
        {
            return BadRequest(ApiResponse<AdminActionDto>.Fail("Debe quedar al menos un admin."));
        }

        await ClearLeadershipAsync(user.Email, cancellationToken);

        var result = await _userManager.DeleteAsync(user);
        if (!result.Succeeded)
        {
            return BadRequest(ApiResponse<AdminActionDto>.Fail(string.Join("; ", result.Errors.Select(e => e.Description))));
        }

        return Ok(ApiResponse<AdminActionDto>.Ok(new AdminActionDto { Ok = true }, "Admin eliminado"));
    }

    /// <summary>Agricultores agrupados por país y proyecto, con conteos.</summary>
    [HttpGet("farmers")]
    [ProducesResponseType(typeof(ApiResponse<FarmerDirectoryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<FarmerDirectoryDto>>> ListFarmers(
        CancellationToken cancellationToken)
    {
        var farmers = await _userManager.GetUsersInRoleAsync(AppRoles.User);
        var ids = farmers.Select(f => f.Id).ToList();
        var locations = await (
            from u in _db.Users.AsNoTracking()
            where ids.Contains(u.Id)
            join city in _db.Ciudades.AsNoTracking() on u.CiuId equals city.CiuId into cities
            from city in cities.DefaultIfEmpty()
            join dep in _db.Departamentos.AsNoTracking() on city.DepoId equals dep.DepoId into deps
            from dep in deps.DefaultIfEmpty()
            join pais in _db.Paises.AsNoTracking() on dep.PaisId equals pais.PaisId into paises
            from pais in paises.DefaultIfEmpty()
            select new { u.Id, Country = pais != null ? pais.PaisNombre : null })
            .ToListAsync(cancellationToken);
        var countryByUser = locations.ToDictionary(x => x.Id, x => x.Country, StringComparer.Ordinal);
        var projects = await _db.Proyectos.AsNoTracking()
            .Include(p => p.Pais)
            .ToListAsync(cancellationToken);
        var projectById = projects.ToDictionary(p => p.ProyId);

        var rows = farmers.Select(f =>
        {
            projectById.TryGetValue(f.ProyId ?? 0, out var project);
            var country = countryByUser.GetValueOrDefault(f.Id);
            if (string.IsNullOrWhiteSpace(country))
            {
                country = project?.Pais?.PaisNombre;
            }

            return new FarmerRowDto
            {
                Id = f.Id,
                Name = f.UsuaNombre,
                Email = f.Email ?? string.Empty,
                Active = f.UsuaActivo,
                CountryName = string.IsNullOrWhiteSpace(country) ? "Sin país" : country.Trim(),
                ProjectName = project is null ? "Sin proyecto" : project.ProyNombre,
            };
        }).ToList();

        var directory = new FarmerDirectoryDto
        {
            Countries = rows
                .GroupBy(r => r.CountryName, StringComparer.OrdinalIgnoreCase)
                .OrderBy(g => g.Key == "Sin país" ? 1 : 0)
                .ThenBy(g => g.Key)
                .Select(g => new FarmerCountryGroupDto
                {
                    CountryName = g.Key,
                    Projects = g
                        .GroupBy(r => r.ProjectName, StringComparer.OrdinalIgnoreCase)
                        .OrderBy(pg => pg.Key == "Sin proyecto" ? 1 : 0)
                        .ThenBy(pg => pg.Key)
                        .Select(pg => new FarmerProjectGroupDto
                        {
                            ProjectName = pg.Key,
                            Farmers = pg.OrderBy(r => r.Name).ToList(),
                        })
                        .ToList(),
                })
                .ToList(),
            Stats = new FarmerStatsDto
            {
                Total = rows.Count,
                Active = rows.Count(r => r.Active),
                WithProject = rows.Count(r => r.ProjectName != "Sin proyecto"),
                WithoutProject = rows.Count(r => r.ProjectName == "Sin proyecto"),
                ByCountry = rows
                    .GroupBy(r => r.CountryName, StringComparer.OrdinalIgnoreCase)
                    .OrderByDescending(g => g.Count())
                    .Select(g => new FarmerStatTileDto { Label = g.Key, Count = g.Count() })
                    .ToList(),
                ByProject = rows
                    .GroupBy(r => r.ProjectName, StringComparer.OrdinalIgnoreCase)
                    .OrderByDescending(g => g.Count())
                    .Select(g => new FarmerStatTileDto { Label = g.Key, Count = g.Count() })
                    .ToList(),
            },
        };

        return Ok(ApiResponse<FarmerDirectoryDto>.Ok(directory));
    }

    private AdminUserDto ToDto(
        ApplicationUser u,
        IReadOnlyList<HidrtbProyecto> projects,
        bool isSuperUser)
    {
        var email = (u.Email ?? string.Empty).Trim();
        var assigned = u.ProyId is int id
            ? projects.FirstOrDefault(p => p.ProyId == id)
            : null;
        var led = projects.FirstOrDefault(p =>
            p.ProyFechaEliminacion == null
            && !string.IsNullOrWhiteSpace(p.ProyLiderCorreo)
            && string.Equals(p.ProyLiderCorreo, email, StringComparison.OrdinalIgnoreCase));
        var project = assigned ?? led;
        return new AdminUserDto
        {
            Id = u.Id,
            Name = u.UsuaNombre,
            Email = email,
            Active = u.UsuaActivo,
            RegisteredAt = u.UsuaFechaRegistro,
            ProjectId = project?.ProyId,
            ProjectName = project?.ProyNombre,
            IsProjectLeader = led is not null && (assigned is null || assigned.ProyId == led.ProyId),
            IsSuperUser = isSuperUser,
        };
    }

    private async Task<AdminUserDto> ToDtoAsync(
        ApplicationUser u,
        CancellationToken cancellationToken)
    {
        var projects = await _db.Proyectos.AsNoTracking().ToListAsync(cancellationToken);
        var dto = ToDto(u, projects, await _userManager.IsInRoleAsync(u, AppRoles.SuperUser));
        var location = await _geo.GetUserLocationByUserIdAsync(u.Id, cancellationToken);
        if (location is null)
        {
            return dto;
        }

        dto.Country = location.CountryName;
        dto.Department = location.DepartmentName;
        dto.City = location.CityName;
        dto.CountryId = location.CountryId;
        dto.DepartmentId = location.DepartmentId;
        dto.CityId = location.CityId;
        return dto;
    }

    /// <summary>
    /// Asigna el proyecto y, si se pide, lo deja como único líder.
    /// Devuelve un mensaje de error o null.
    /// </summary>
    private async Task<string?> ApplyProjectAsync(
        ApplicationUser user,
        int? projectId,
        bool projectLeader,
        bool allowWithoutProject,
        CancellationToken cancellationToken)
    {
        var email = (user.Email ?? string.Empty).Trim().ToLowerInvariant();
        if (projectId is not > 0)
        {
            if (!allowWithoutProject)
            {
                return "Debe asignar un proyecto.";
            }

            if (projectLeader)
            {
                return "Para ser líder debe asignar un proyecto.";
            }

            await ClearLeadershipAsync(email, cancellationToken);
            user.ProyId = null;
            user.UsuaFechaActualizacion = DateTime.UtcNow;
            await _userManager.UpdateAsync(user);
            return null;
        }

        var project = await _db.Proyectos.FirstOrDefaultAsync(
            p => p.ProyId == projectId && p.ProyFechaEliminacion == null,
            cancellationToken);
        if (project is null || !project.ProyActivo)
        {
            return "El proyecto no está disponible.";
        }

        if (projectLeader
            && !string.IsNullOrWhiteSpace(project.ProyLiderCorreo)
            && !string.Equals(project.ProyLiderCorreo, email, StringComparison.OrdinalIgnoreCase))
        {
            return $"El proyecto «{project.ProyNombre}» ya tiene un líder. Solo puede haber uno.";
        }

        var previous = await _db.Proyectos
            .Where(p => p.ProyLiderCorreo == email && p.ProyId != project.ProyId)
            .ToListAsync(cancellationToken);
        foreach (var old in previous)
        {
            old.ProyLiderNombre = null;
            old.ProyLiderCorreo = null;
            old.ProyFechaActualizacion = DateTime.UtcNow;
        }

        if (projectLeader)
        {
            project.ProyLiderNombre = user.UsuaNombre.Trim();
            project.ProyLiderCorreo = email;
            project.ProyFechaActualizacion = DateTime.UtcNow;
        }
        else if (string.Equals(project.ProyLiderCorreo, email, StringComparison.OrdinalIgnoreCase))
        {
            project.ProyLiderNombre = null;
            project.ProyLiderCorreo = null;
            project.ProyFechaActualizacion = DateTime.UtcNow;
        }

        user.ProyId = project.ProyId;
        user.UsuaFechaActualizacion = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);
        await _db.SaveChangesAsync(cancellationToken);
        return null;
    }

    private async Task ClearLeadershipAsync(string? email, CancellationToken cancellationToken)
    {
        var normalized = (email ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return;
        }

        var led = await _db.Proyectos
            .Where(p => p.ProyLiderCorreo == normalized)
            .ToListAsync(cancellationToken);
        foreach (var project in led)
        {
            project.ProyLiderNombre = null;
            project.ProyLiderCorreo = null;
            project.ProyFechaActualizacion = DateTime.UtcNow;
        }

        if (led.Count > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
    }
}

/// <summary>DTO de admin para listado/detalle.</summary>
public sealed class AdminUserDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool Active { get; set; }
    public DateTime RegisteredAt { get; set; }
    public string? Country { get; set; }
    public string? Department { get; set; }
    public string? City { get; set; }
    public int? CountryId { get; set; }
    public int? DepartmentId { get; set; }
    public int? CityId { get; set; }
    public int? ProjectId { get; set; }
    public string? ProjectName { get; set; }
    public bool IsProjectLeader { get; set; }
    public bool IsSuperUser { get; set; }
}

/// <summary>Request para crear admin.</summary>
public sealed class CreateAdminRequest
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public int ProjectId { get; set; }
    public bool ProjectLeader { get; set; }
}

/// <summary>Request para actualizar admin.</summary>
public sealed class UpdateAdminRequest
{
    public string Name { get; set; } = string.Empty;
    public int? ProjectId { get; set; }
    public bool ProjectLeader { get; set; }
}

/// <summary>Directorio de agricultores para el admin.</summary>
public sealed class FarmerDirectoryDto
{
    public List<FarmerCountryGroupDto> Countries { get; set; } = [];
    public FarmerStatsDto Stats { get; set; } = new();
}

/// <summary>Agricultores de un país.</summary>
public sealed class FarmerCountryGroupDto
{
    public string CountryName { get; set; } = string.Empty;
    public List<FarmerProjectGroupDto> Projects { get; set; } = [];
}

/// <summary>Agricultores de un proyecto dentro de un país.</summary>
public sealed class FarmerProjectGroupDto
{
    public string ProjectName { get; set; } = string.Empty;
    public List<FarmerRowDto> Farmers { get; set; } = [];
}

/// <summary>Agricultor en el directorio.</summary>
public sealed class FarmerRowDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool Active { get; set; }
    public string CountryName { get; set; } = string.Empty;
    public string ProjectName { get; set; } = string.Empty;
}

/// <summary>Conteos del directorio.</summary>
public sealed class FarmerStatsDto
{
    public int Total { get; set; }
    public int Active { get; set; }
    public int WithProject { get; set; }
    public int WithoutProject { get; set; }
    public List<FarmerStatTileDto> ByCountry { get; set; } = [];
    public List<FarmerStatTileDto> ByProject { get; set; } = [];
}

/// <summary>Un conteo para una baldosa.</summary>
public sealed class FarmerStatTileDto
{
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
}

/// <summary>Request para activar/inactivar.</summary>
public sealed class SetAdminActiveRequest
{
    public bool Active { get; set; }
}

/// <summary>Respuesta de acciones sin entidad.</summary>
public sealed class AdminActionDto
{
    public bool Ok { get; set; }
}
