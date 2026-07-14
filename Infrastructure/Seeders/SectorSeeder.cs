using Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Seeders;

internal static class SectorSeeder
{
    public const int AdministracionId = 1;
    private static readonly DateTime SeedDate = new(2026, 7, 14, 0, 0, 0, DateTimeKind.Utc);

    public static void Seed(this EntityTypeBuilder<Sector> builder)
    {
        builder.HasData(new Sector
        {
            Id = AdministracionId,
            Nombre = "Administracion",
            Activo = true,
            FechaCreacion = SeedDate,
            FechaModificacion = SeedDate,
            EliminadoLogicamente = false
        });
    }
}
