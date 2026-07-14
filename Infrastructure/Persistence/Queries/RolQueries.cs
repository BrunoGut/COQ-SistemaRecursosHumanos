using Application.Common.Contracts;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Queries;

internal sealed class RolQueries : IRolQueries
{
    private readonly ApplicationDbContext _context;

    public RolQueries(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<List<Rol>> ListAsync(CancellationToken cancellationToken)
    {
        return _context.Roles
            .AsNoTracking()
            .OrderBy(rol => rol.Nombre)
            .ToListAsync(cancellationToken);
    }

    public Task<List<Rol>> GetByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken)
    {
        return _context.Roles
            .AsNoTracking()
            .Where(rol => ids.Contains(rol.Id))
            .ToListAsync(cancellationToken);
    }

    public Task<Rol?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return _context.Roles
            .AsNoTracking()
            .FirstOrDefaultAsync(rol => rol.Id == id, cancellationToken);
    }
}
