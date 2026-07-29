using Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Seeders;

internal static class SectorSeeder
{
    public const int AdministracionId = 1;
    public const int RecursosHumanosId = 2;
    public const int OperacionesId = 3;
    public const int SistemasId = 4;
    public const int ProduccionId = 5;
    public const int MantenimientoId = 6;
    public const int LogisticaId = 7;

    private static readonly DateTime SeedDate = new(2026, 7, 14, 0, 0, 0, DateTimeKind.Utc);

    public static void Seed(this EntityTypeBuilder<Sector> builder)
    {
        builder.HasData(
            Create(AdministracionId, "Administracion"),
            Create(RecursosHumanosId, "Recursos Humanos"),
            Create(OperacionesId, "Operaciones"),
            Create(SistemasId, "Sistemas"));
            //Create(ProduccionId, "Produccion"),
            //Create(MantenimientoId, "Mantenimiento"),
            //Create(LogisticaId, "Logistica"));
    }

    private static Sector Create(int id, string nombre)
    {
        return new Sector
        {
            Id = id,
            Nombre = nombre,
            Activo = true,
            FechaCreacion = SeedDate,
            FechaModificacion = SeedDate,
            EliminadoLogicamente = false
        };
    }
}
