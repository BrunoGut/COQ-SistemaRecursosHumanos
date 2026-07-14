using Application.Common.Security;
using Domain.Entities;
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

        builder.HasIndex(rol => rol.Nombre)
            .IsUnique();

        builder.HasData(
            new Rol { Id = RoleIds.Administrador, Nombre = RoleNames.Administrador },
            new Rol { Id = RoleIds.Jefe, Nombre = RoleNames.Jefe },
            new Rol { Id = RoleIds.Empleado, Nombre = RoleNames.Empleado },
            new Rol { Id = RoleIds.RecursosHumanos, Nombre = RoleNames.RecursosHumanos });
    }
}
