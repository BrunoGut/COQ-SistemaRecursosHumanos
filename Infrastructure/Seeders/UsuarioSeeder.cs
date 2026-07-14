using Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Seeders;

internal static class UsuarioSeeder
{
    public const int AdministradorId = 1;
    private const string AdministradorPasswordHash = "PBKDF2$100000$VGVtcGxhdGVTZWVkU2FsdCE=$ixiua9JAu60pcZEiVojE/RwinRwbq5iNUNDHSRS83Po=";
    private static readonly DateTime SeedDate = new(2026, 7, 14, 0, 0, 0, DateTimeKind.Utc);

    public static void Seed(this EntityTypeBuilder<Usuario> builder)
    {
        builder.HasData(new Usuario
        {
            Id = AdministradorId,
            NombreUsuario = "bgutierrez",
            Nombre = "Bruno",
            Apellido = "Gutierrez",
            PasswordHash = AdministradorPasswordHash,
            Legajo = "1",
            SectorId = SectorSeeder.AdministracionId,
            Activo = true,
            FechaCreacion = SeedDate,
            FechaModificacion = SeedDate,
            EliminadoLogicamente = false
        });
    }
}
