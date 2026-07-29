using Application.Common.Security;
using Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Seeders;

internal static class RolSeeder
{
    public static void Seed(this EntityTypeBuilder<Rol> builder)
    {
        builder.HasData(
            new Rol { Id = RoleIds.Administrador, Nombre = RoleNames.Administrador, Activo = true },
            new Rol { Id = RoleIds.Jefe, Nombre = RoleNames.Jefe, Activo = true },
            new Rol { Id = RoleIds.Empleado, Nombre = RoleNames.Empleado, Activo = true },
            new Rol { Id = RoleIds.RecursosHumanos, Nombre = RoleNames.RecursosHumanos, Activo = true });
    }
}
