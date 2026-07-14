using Domain.Entities;

namespace Application.Common.Contracts;

public interface ISectorQueries
{
    Task<Sector?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<bool> ExistsByNombreAsync(string nombre, int? excludingId, CancellationToken cancellationToken);
    Task<List<Sector>> ListAsync(bool? activo, CancellationToken cancellationToken);
}
