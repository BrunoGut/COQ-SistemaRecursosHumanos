using Domain.Entities;
using Infrastructure.Seeders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

internal sealed class RolConfiguration : IEntityTypeConfiguration<Rol>
{
    public void Configure(EntityTypeBuilder<Rol> builder)
    {
        builder.ToTable("Roles");
        builder.HasKey(rol => rol.Id);

        builder.Property(rol => rol.Nombre)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(rol => rol.Activo)
            .HasDefaultValue(true)
            .IsRequired();

        builder.HasIndex(rol => rol.Nombre)
            .IsUnique();

        builder.Seed();
    }
}
