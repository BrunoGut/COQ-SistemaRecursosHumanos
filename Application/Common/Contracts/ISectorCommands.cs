using Domain.Entities;

namespace Application.Common.Contracts;

public interface ISectorCommands
{
    Task AddAsync(Sector sector, CancellationToken cancellationToken);
    Task UpdateAsync(Sector sector, CancellationToken cancellationToken);
    Task SetActivoAsync(int sectorId, bool activo, DateTime utcNow, CancellationToken cancellationToken);
}
