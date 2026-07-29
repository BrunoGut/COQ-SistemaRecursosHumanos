using Domain.Entities;

namespace Application.Common.Contracts;

public interface IBancoHorasCommands
{
    Task AddAsync(MovimientoBancoHoras movimiento, CancellationToken cancellationToken);
    Task UpdateAsync(MovimientoBancoHoras movimiento, CancellationToken cancellationToken);
}
