using Domain.Entities;
using Infrastructure.Seeders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

internal sealed class SectorConfiguration : IEntityTypeConfiguration<Sector>
{
    public void Configure(EntityTypeBuilder<Sector> builder)
    {
        builder.ToTable("Sectores");
        builder.HasKey(sector => sector.Id);

        builder.Property(sector => sector.Nombre)
            .HasMaxLength(100)
            .IsRequired();

        builder.HasIndex(sector => sector.Nombre)
            .IsUnique();

        builder.Property(sector => sector.FechaCreacion).IsRequired();
        builder.Property(sector => sector.FechaModificacion).IsRequired();

        builder.Seed();
    }
}
