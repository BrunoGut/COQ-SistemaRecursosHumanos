namespace Application.Common.Contracts;

public interface IAuditoriaCommands
{
    Task AddAsync(Domain.Entities.Auditoria auditoria, CancellationToken cancellationToken);
}
