using Domain.Entities;

namespace Application.Common.Contracts;

public interface IRolQueries
{
    Task<List<Rol>> ListAsync(CancellationToken cancellationToken);
    Task<List<Rol>> GetByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken);
    Task<Rol?> GetByIdAsync(int id, CancellationToken cancellationToken);
}
