using Domain.Entities;

namespace Application.Common.Contracts;

public interface ILiquidacionHoraExtraCommands
{
    Task AddAsync(LiquidacionHoraExtra liquidacion, CancellationToken cancellationToken);
    Task UpdateAsync(LiquidacionHoraExtra liquidacion, CancellationToken cancellationToken);
    Task UpsertRangeAsync(IReadOnlyCollection<LiquidacionHoraExtra> liquidaciones, CancellationToken cancellationToken);
}
