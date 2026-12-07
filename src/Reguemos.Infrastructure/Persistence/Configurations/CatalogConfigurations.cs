using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Reguemos.Domain.Entities;

namespace Reguemos.Infrastructure.Persistence.Configurations;

/// <summary>Configuración EF de HidrtbRed.</summary>
public class HidrtbRedConfiguration : IEntityTypeConfiguration<HidrtbRed>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<HidrtbRed> builder)
    {
        builder.ToTable("HidrtbRed", t => t.ExcludeFromMigrations());
        builder.HasKey(x => x.RedId);
        builder.Property(x => x.RedId).HasColumnName("Red_Id").ValueGeneratedOnAdd();
        builder.Property(x => x.RedNombre).HasColumnName("Red_Nombre").HasMaxLength(50).IsRequired();
        builder.Property(x => x.PaisId).HasColumnName("Pais_Id");
        builder.Property(x => x.RedVisualitiId).HasColumnName("Red_VisualitiId");
        builder.HasIndex(x => x.RedNombre).IsUnique();
        builder.HasIndex(x => x.RedVisualitiId)
            .IsUnique()
            .HasFilter("[Red_VisualitiId] IS NOT NULL");
        builder.HasOne(x => x.Pais).WithMany().HasForeignKey(x => x.PaisId);
    }
}

/// <summary>Configuración EF de HidrtbCultivo.</summary>
public class HidrtbCultivoConfiguration : IEntityTypeConfiguration<HidrtbCultivo>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<HidrtbCultivo> builder)
    {
        builder.ToTable("HidrtbCultivo", t => t.ExcludeFromMigrations());
        builder.HasKey(x => x.CultId);
        builder.Property(x => x.CultId).HasColumnName("Cult_Id").ValueGeneratedOnAdd();
        builder.Property(x => x.CultNombre).HasColumnName("Cult_Nombre").HasMaxLength(100).IsRequired();
        builder.Property(x => x.CultCapacidadCampo).HasColumnName("Cult_CapacidadCampo").HasPrecision(8, 2);
        builder.Property(x => x.CultPorcentajeMaximo).HasColumnName("Cult_PorcentajeMaximo").HasPrecision(8, 2);
        builder.Property(x => x.CultDecisionRiego).HasColumnName("Cult_DecisionRiego").HasPrecision(8, 2);
        builder.Property(x => x.CultActivo).HasColumnName("Cult_Activo");
        builder.Property(x => x.CultFechaCreacion).HasColumnName("Cult_FechaCreacion");
        builder.Property(x => x.CultFechaActualizacion).HasColumnName("Cult_FechaActualizacion");
        builder.HasIndex(x => x.CultNombre).IsUnique();
    }
}

/// <summary>Configuración EF de HidrtbSensorMeta.</summary>
public class HidrtbSensorMetaConfiguration : IEntityTypeConfiguration<HidrtbSensorMeta>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<HidrtbSensorMeta> builder)
    {
        builder.ToTable("HidrtbSensorMeta", t => t.ExcludeFromMigrations());
        builder.HasKey(x => x.MetaId);
        builder.Property(x => x.MetaId).HasColumnName("Meta_Id").ValueGeneratedOnAdd();
        builder.Property(x => x.SensNombre).HasColumnName("Sens_Nombre").HasMaxLength(50).IsRequired();
        builder.Property(x => x.CultId).HasColumnName("Cult_Id");
        builder.Property(x => x.SensFinca).HasColumnName("Sens_Finca").HasMaxLength(150);
        builder.Property(x => x.SensCcEstimado).HasColumnName("Sens_CCEstimado").HasPrecision(5, 2);
        builder.Property(x => x.SensMetodoCc).HasColumnName("Sens_MetodoCC").HasMaxLength(50);
        builder.Property(x => x.SensFechaEstimacionCc).HasColumnName("Sens_FechaEstimacionCC");
        builder.Property(x => x.MetaActivo).HasColumnName("Meta_Activo");
        builder.Property(x => x.MetaFechaCreacion).HasColumnName("Meta_FechaCreacion");
        builder.Property(x => x.MetaFechaActualizacion).HasColumnName("Meta_FechaActualizacion");
        builder.HasIndex(x => x.SensNombre).IsUnique();
        builder.HasOne(x => x.Cultivo).WithMany(c => c.SensorMetas).HasForeignKey(x => x.CultId);
    }
}

/// <summary>Configuración EF de HidrtbMetodoCC.</summary>
public class HidrtbMetodoCCConfiguration : IEntityTypeConfiguration<HidrtbMetodoCC>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<HidrtbMetodoCC> builder)
    {
        builder.ToTable("HidrtbMetodoCC", t => t.ExcludeFromMigrations());
        builder.HasKey(x => x.MetoId);
        builder.Property(x => x.MetoId).HasColumnName("Meto_Id").ValueGeneratedOnAdd();
        builder.Property(x => x.MetoNombre).HasColumnName("Meto_Nombre").HasMaxLength(120).IsRequired();
        builder.Property(x => x.MetoDescripcion).HasColumnName("Meto_Descripcion").HasMaxLength(500);
        builder.Property(x => x.MetoActivo).HasColumnName("Meto_Activo");
        builder.Property(x => x.MetoFechaCreacion).HasColumnName("Meto_FechaCreacion");
        builder.Property(x => x.MetoFechaActualizacion).HasColumnName("Meto_FechaActualizacion");
        builder.HasIndex(x => x.MetoNombre).IsUnique();
    }
}

/// <summary>Configuración EF de HidrtbProyecto.</summary>
public class HidrtbProyectoConfiguration : IEntityTypeConfiguration<HidrtbProyecto>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<HidrtbProyecto> builder)
    {
        builder.ToTable("HidrtbProyecto", t => t.ExcludeFromMigrations());
        builder.HasKey(x => x.ProyId);
        builder.Property(x => x.ProyId).HasColumnName("Proy_Id").ValueGeneratedOnAdd();
        builder.Property(x => x.ProyNombre).HasColumnName("Proy_Nombre").HasMaxLength(120).IsRequired();
        builder.Property(x => x.ProyDescripcion).HasColumnName("Proy_Descripcion").HasMaxLength(500);
        builder.Property(x => x.ProyLiderNombre).HasColumnName("Proy_LiderNombre").HasMaxLength(150);
        builder.Property(x => x.ProyLiderCorreo).HasColumnName("Proy_LiderCorreo").HasMaxLength(256);
        builder.Property(x => x.PaisId).HasColumnName("Pais_Id");
        builder.Property(x => x.ProyActivo).HasColumnName("Proy_Activo");
        builder.Property(x => x.ProyFechaCreacion).HasColumnName("Proy_FechaCreacion");
        builder.Property(x => x.ProyFechaActualizacion).HasColumnName("Proy_FechaActualizacion");
        builder.Property(x => x.ProyFechaEliminacion).HasColumnName("Proy_FechaEliminacion");
        builder.HasIndex(x => x.ProyNombre).IsUnique();
        builder.HasOne(x => x.Pais).WithMany().HasForeignKey(x => x.PaisId);
    }
}

/// <summary>Configuración EF de HidrtbProyectoEstacion.</summary>
public class HidrtbProyectoEstacionConfiguration : IEntityTypeConfiguration<HidrtbProyectoEstacion>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<HidrtbProyectoEstacion> builder)
    {
        builder.ToTable("HidrtbProyectoEstacion", t => t.ExcludeFromMigrations());
        builder.HasKey(x => x.PrestId);
        builder.Property(x => x.PrestId).HasColumnName("Prest_Id").ValueGeneratedOnAdd();
        builder.Property(x => x.ProyId).HasColumnName("Proy_Id");
        builder.Property(x => x.SensNombre).HasColumnName("Sens_Nombre").HasMaxLength(50).IsRequired();
        builder.Property(x => x.PrestActivo).HasColumnName("Prest_Activo");
        builder.Property(x => x.PrestRetenido).HasColumnName("Prest_Retenido");
        builder.Property(x => x.PrestFechaCreacion).HasColumnName("Prest_FechaCreacion");
        builder.Property(x => x.PrestFechaActualizacion).HasColumnName("Prest_FechaActualizacion");
        builder.HasIndex(x => new { x.ProyId, x.SensNombre }).IsUnique();
        builder.HasOne(x => x.Proyecto).WithMany(p => p.Estaciones).HasForeignKey(x => x.ProyId);
    }
}

/// <summary>Configuración EF de HidrtbUsuarioEstacion.</summary>
public class HidrtbUsuarioEstacionConfiguration : IEntityTypeConfiguration<HidrtbUsuarioEstacion>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<HidrtbUsuarioEstacion> builder)
    {
        builder.ToTable("HidrtbUsuarioEstacion", t => t.ExcludeFromMigrations());
        builder.HasKey(x => x.UsestId);
        builder.Property(x => x.UsestId).HasColumnName("Usest_Id").ValueGeneratedOnAdd();
        builder.Property(x => x.UsuaId).HasColumnName("Usua_Id").HasMaxLength(450).IsRequired();
        builder.Property(x => x.SensNombre).HasColumnName("Sens_Nombre").HasMaxLength(50).IsRequired();
        builder.Property(x => x.CultId).HasColumnName("Cult_Id");
        builder.Property(x => x.UsestActivo).HasColumnName("Usest_Activo");
        builder.Property(x => x.UsestFechaCreacion).HasColumnName("Usest_FechaCreacion");
        builder.Property(x => x.UsestFechaActualizacion).HasColumnName("Usest_FechaActualizacion");
        builder.HasIndex(x => new { x.UsuaId, x.SensNombre }).IsUnique();
        builder.HasOne(x => x.Cultivo).WithMany().HasForeignKey(x => x.CultId);
    }
}
