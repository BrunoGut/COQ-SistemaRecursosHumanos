using Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Seeders;

internal static class UsuarioSeeder
{
    public const int AdministradorId = 1;
    private const string AdministradorPasswordHash = "PBKDF2$100000$VGVtcGxhdGVTZWVkU2FsdCE=$JESyJ2q85Exg0YG7GIDEVNhTGC7Umk7M0a6a/UhDUjU=";
    private static readonly DateTime SeedDate = new(2026, 7, 14, 0, 0, 0, DateTimeKind.Utc);

    public static void Seed(this EntityTypeBuilder<Usuario> builder)
    {
        builder.HasData(new Usuario
        {
            Id = AdministradorId,
            NombreUsuario = "admin",
            Nombre = "Admin",
            Apellido = "Admin",
            PasswordHash = AdministradorPasswordHash,
            Legajo = "1",
            SectorId = null,
            Activo = true,
            FechaCreacion = SeedDate,
            FechaModificacion = SeedDate,
            EliminadoLogicamente = false
        });
    }
}
