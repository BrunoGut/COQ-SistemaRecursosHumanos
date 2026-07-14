using Application.Common.Security;
using Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Seeders;

internal static class UsuarioRolSeeder
{
    private static readonly DateTime SeedDate = new(2026, 7, 14, 0, 0, 0, DateTimeKind.Utc);

    public static void Seed(this EntityTypeBuilder<UsuarioRol> builder)
    {
        builder.HasData(new UsuarioRol
        {
            UsuarioId = UsuarioSeeder.AdministradorId,
            RolId = RoleIds.Administrador,
            FechaAsignacion = SeedDate,
            AsignadoPorUsuarioId = null,
            Activo = true
        });
    }
}
