using Application.Common.Contracts;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Commands;

internal sealed class RolCommands : IRolCommands
{
    private readonly ApplicationDbContext _context;

    public RolCommands(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Rol rol, CancellationToken cancellationToken)
    {
        await _context.Roles.AddAsync(rol, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(int id, string nombre, CancellationToken cancellationToken)
    {
        var rol = await _context.Roles.FirstAsync(item => item.Id == id, cancellationToken);
        rol.Nombre = nombre;
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task SetActivoAsync(int id, bool activo, CancellationToken cancellationToken)
    {
        var rol = await _context.Roles.FirstAsync(item => item.Id == id, cancellationToken);
        rol.Activo = activo;
        await _context.SaveChangesAsync(cancellationToken);
    }
}
