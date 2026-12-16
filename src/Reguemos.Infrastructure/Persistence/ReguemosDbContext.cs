using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Reguemos.Domain.Entities;
using Reguemos.Infrastructure.Identity;

namespace Reguemos.Infrastructure.Persistence;

/// <summary>
/// Contexto EF Core con soporte de Identity. Todas las tablas usan prefijo Regutb.
/// </summary>
public class ReguemosDbContext : IdentityDbContext<ApplicationUser, IdentityRole, string>
{
    /// <summary>Inicializa el contexto.</summary>
    public ReguemosDbContext(DbContextOptions<ReguemosDbContext> options) : base(options)
    {
    }

    /// <summary>Países.</summary>
    public DbSet<RegutbPais> Paises => Set<RegutbPais>();

    /// <summary>Departamentos.</summary>
    public DbSet<RegutbDepartamento> Departamentos => Set<RegutbDepartamento>();

    /// <summary>Ciudades.</summary>
    public DbSet<RegutbCiudad> Ciudades => Set<RegutbCiudad>();

    /// <summary>Redes de sensores.</summary>
    public DbSet<RegutbRed> Redes => Set<RegutbRed>();

    /// <summary>Cultivos.</summary>
    public DbSet<RegutbCultivo> Cultivos => Set<RegutbCultivo>();

    /// <summary>Metadatos de sensores Visualiti (cultivo / CC).</summary>
    public DbSet<RegutbSensorMeta> SensorMetas => Set<RegutbSensorMeta>();

    /// <summary>Métodos para capacidad de campo.</summary>
    public DbSet<RegutbMetodoCC> MetodosCC => Set<RegutbMetodoCC>();

    /// <summary>Registros de la calculadora de riego.</summary>
    public DbSet<RegutbCalculoRiego> CalculosRiego => Set<RegutbCalculoRiego>();

    /// <summary>Notas de evento de riego.</summary>
    public DbSet<RegutbNotaEventoRiego> NotasEventoRiego => Set<RegutbNotaEventoRiego>();

    /// <summary>Proyectos / grupos de estaciones.</summary>
    public DbSet<RegutbProyecto> Proyectos => Set<RegutbProyecto>();

    /// <summary>Estaciones asignadas a proyectos.</summary>
    public DbSet<RegutbProyectoEstacion> ProyectoEstaciones => Set<RegutbProyectoEstacion>();

    /// <summary>Estaciones asignadas a agricultores.</summary>
    public DbSet<RegutbUsuarioEstacion> UsuarioEstaciones => Set<RegutbUsuarioEstacion>();

    /// <summary>Aperturas de la app.</summary>
    public DbSet<RegutbAuditoriaIngreso> AuditoriaIngresos => Set<RegutbAuditoriaIngreso>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Identity configures its entities first
        base.OnModelCreating(modelBuilder);

        // Apply our EF configurations (picks up ApplicationUserConfiguration, etc.)
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ReguemosDbContext).Assembly);

        // Rename remaining Identity tables to Regutb prefix
        modelBuilder.Entity<IdentityRole>().ToTable("RegutbRol");
        modelBuilder.Entity<IdentityUserRole<string>>().ToTable("RegutbUsuarioRol");
        modelBuilder.Entity<IdentityUserClaim<string>>().ToTable("RegutbUsuarioClaim");
        modelBuilder.Entity<IdentityUserLogin<string>>().ToTable("RegutbUsuarioLogin");
        modelBuilder.Entity<IdentityUserToken<string>>().ToTable("RegutbUsuarioToken");
        modelBuilder.Entity<IdentityRoleClaim<string>>().ToTable("RegutbRolClaim");
    }
}
