using Domain.Entities;

namespace Application.Common.Contracts;

public interface IRolQueries
{
    Task<List<Rol>> ListAsync(bool? activo, CancellationToken cancellationToken);
    Task<List<Rol>> GetByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken);
    Task<Rol?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<bool> ExistsByNombreAsync(string nombre, int? excludingId, CancellationToken cancellationToken);
}
