using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Reguemos.Domain.Entities;

namespace Reguemos.Infrastructure.Persistence.Configurations;

/// <summary>Configuración EF de RegutbPais.</summary>
public class RegutbPaisConfiguration : IEntityTypeConfiguration<RegutbPais>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<RegutbPais> builder)
    {
        builder.ToTable("RegutbPais", t => t.ExcludeFromMigrations());
        builder.HasKey(x => x.PaisId);
        builder.Property(x => x.PaisId).HasColumnName("Pais_Id");
        builder.Property(x => x.PaisNombre).HasColumnName("Pais_Nombre").HasMaxLength(255).IsRequired();
        builder.Property(x => x.PaisEstado).HasColumnName("Pais_Estado").HasDefaultValue(2);
        builder.Property(x => x.PaisLatMin).HasColumnName("Pais_LatMin").HasPrecision(9, 5);
        builder.Property(x => x.PaisLatMax).HasColumnName("Pais_LatMax").HasPrecision(9, 5);
        builder.Property(x => x.PaisLngMin).HasColumnName("Pais_LngMin").HasPrecision(9, 5);
        builder.Property(x => x.PaisLngMax).HasColumnName("Pais_LngMax").HasPrecision(9, 5);
        builder.Property(x => x.PaisZonaHoraria).HasColumnName("Pais_ZonaHoraria").HasMaxLength(64);
    }
}

/// <summary>Configuración EF de RegutbDepartamento.</summary>
public class RegutbDepartamentoConfiguration : IEntityTypeConfiguration<RegutbDepartamento>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<RegutbDepartamento> builder)
    {
        builder.ToTable("RegutbDepartamento", t => t.ExcludeFromMigrations());
        builder.HasKey(x => x.DepoId);
        builder.Property(x => x.DepoId).HasColumnName("Depo_Id");
        builder.Property(x => x.PaisId).HasColumnName("Pais_Id");
        builder.Property(x => x.DepoCode).HasColumnName("Depo_Code").HasMaxLength(50).IsRequired();
        builder.Property(x => x.DepoNombre).HasColumnName("Depo_Nombre").HasMaxLength(255).IsRequired();
        builder.HasIndex(x => new { x.PaisId, x.DepoCode }).IsUnique();
        builder.HasOne(x => x.Pais).WithMany(p => p.Departamentos).HasForeignKey(x => x.PaisId);
    }
}

/// <summary>Configuración EF de RegutbCiudad.</summary>
public class RegutbCiudadConfiguration : IEntityTypeConfiguration<RegutbCiudad>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<RegutbCiudad> builder)
    {
        builder.ToTable("RegutbCiudad", t => t.ExcludeFromMigrations());
        builder.HasKey(x => x.CiuId);
        builder.Property(x => x.CiuId).HasColumnName("Ciu_Id");
        builder.Property(x => x.CiuNombre).HasColumnName("Ciu_Nombre").HasMaxLength(255).IsRequired();
        builder.Property(x => x.DepoId).HasColumnName("Depo_Id");
        builder.Property(x => x.CiuCod).HasColumnName("Ciu_Cod").HasMaxLength(50).IsRequired();
        builder.HasIndex(x => new { x.DepoId, x.CiuCod }).IsUnique();
        builder.HasOne(x => x.Departamento).WithMany(d => d.Ciudades).HasForeignKey(x => x.DepoId);
    }
}
