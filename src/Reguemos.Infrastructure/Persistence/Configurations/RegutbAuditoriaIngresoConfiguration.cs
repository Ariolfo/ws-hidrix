using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Reguemos.Domain.Entities;

namespace Reguemos.Infrastructure.Persistence.Configurations;

/// <summary>Configuración EF de RegutbAuditoriaIngreso.</summary>
public class RegutbAuditoriaIngresoConfiguration : IEntityTypeConfiguration<RegutbAuditoriaIngreso>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<RegutbAuditoriaIngreso> builder)
    {
        builder.ToTable("RegutbAuditoriaIngreso", t => t.ExcludeFromMigrations());
        builder.HasKey(x => x.AudiId);
        builder.Property(x => x.AudiId).HasColumnName("Audi_Id").ValueGeneratedOnAdd();
        builder.Property(x => x.UsuaId).HasColumnName("Usua_Id").HasMaxLength(450).IsRequired();
        builder.Property(x => x.AudiFechaUtc).HasColumnName("Audi_FechaUtc");
        builder.Property(x => x.AudiRuta).HasColumnName("Audi_Ruta").HasMaxLength(200).IsRequired();
        builder.Property(x => x.AudiLat).HasColumnName("Audi_Lat").HasPrecision(9, 6);
        builder.Property(x => x.AudiLng).HasColumnName("Audi_Lng").HasPrecision(9, 6);
        builder.Property(x => x.AudiPlataforma).HasColumnName("Audi_Plataforma").HasMaxLength(32);
        builder.HasIndex(x => x.UsuaId);
        builder.HasIndex(x => x.AudiFechaUtc);
    }
}
