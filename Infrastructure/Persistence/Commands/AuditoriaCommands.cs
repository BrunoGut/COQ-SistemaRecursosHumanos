using Application.Common.Contracts;
using Domain.Entities;

namespace Infrastructure.Persistence.Commands;

internal sealed class AuditoriaCommands : IAuditoriaCommands
{
    private readonly ApplicationDbContext _context;

    public AuditoriaCommands(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Auditoria auditoria, CancellationToken cancellationToken)
    {
        _context.Auditorias.Add(auditoria);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
