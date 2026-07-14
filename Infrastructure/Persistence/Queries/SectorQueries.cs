using Application.Common.Contracts;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Queries;

internal sealed class SectorQueries : ISectorQueries
{
    private readonly ApplicationDbContext _context;

    public SectorQueries(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<Sector?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return _context.Sectores
            .AsNoTracking()
            .FirstOrDefaultAsync(sector => sector.Id == id && !sector.EliminadoLogicamente, cancellationToken);
    }

    public Task<bool> ExistsByNombreAsync(string nombre, int? excludingId, CancellationToken cancellationToken)
    {
        var nombreNormalizado = nombre.Trim();
        return _context.Sectores.AnyAsync(
            sector => sector.Nombre == nombreNormalizado
                && !sector.EliminadoLogicamente
                && (!excludingId.HasValue || sector.Id != excludingId.Value),
            cancellationToken);
    }

    public Task<List<Sector>> ListAsync(bool? activo, CancellationToken cancellationToken)
    {
        return _context.Sectores
            .AsNoTracking()
            .Where(sector => !sector.EliminadoLogicamente)
            .Where(sector => !activo.HasValue || sector.Activo == activo.Value)
            .OrderBy(sector => sector.Nombre)
            .ToListAsync(cancellationToken);
    }
}
