using Domain.Entities;

namespace Application.Common.Contracts;

public interface IRolCommands
{
    Task AddAsync(Rol rol, CancellationToken cancellationToken);
    Task UpdateAsync(int id, string nombre, CancellationToken cancellationToken);
    Task SetActivoAsync(int id, bool activo, CancellationToken cancellationToken);
}
