using Application.Common.Contracts;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Commands;

internal sealed class SectorCommands : ISectorCommands
{
    private readonly ApplicationDbContext _context;

    public SectorCommands(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Sector sector, CancellationToken cancellationToken)
    {
        await _context.Sectores.AddAsync(sector, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Sector sector, CancellationToken cancellationToken)
    {
        var actual = await _context.Sectores.FirstAsync(item => item.Id == sector.Id, cancellationToken);
        actual.Nombre = sector.Nombre;
        actual.FechaModificacion = sector.FechaModificacion;
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task SetActivoAsync(int sectorId, bool activo, DateTime utcNow, CancellationToken cancellationToken)
    {
        var sector = await _context.Sectores.FirstAsync(item => item.Id == sectorId, cancellationToken);
        sector.Activo = activo;
        sector.FechaModificacion = utcNow;
        await _context.SaveChangesAsync(cancellationToken);
    }
}
