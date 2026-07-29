using Application.BancoHoras;
using Domain.Entities;

namespace Application.Common.Contracts;

public interface IBancoHorasQueries
{
    Task<MovimientoBancoHoras?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<BancoHorasMovimientoDetailsDto?> GetDetailsAsync(int id, CancellationToken cancellationToken);
    Task<BancoHorasSaldoDto?> GetSaldoByEmpleadoAsync(int empleadoId, CancellationToken cancellationToken);
    Task<BancoHorasSaldoDto?> GetSaldoByEmpleadoOrLegajoAsync(int? empleadoId, string? legajo, CancellationToken cancellationToken);
    Task<List<BancoHorasSaldoDto>> ListSaldosAsync(BancoHorasSaldoFilter filter, CancellationToken cancellationToken);
    Task<List<BancoHorasMovimientoListItemDto>> ListMovimientosAsync(int empleadoId, BancoHorasMovimientoFilter filter, CancellationToken cancellationToken);
    Task<int> GetSaldoMinutosAsync(int empleadoId, CancellationToken cancellationToken);
    Task<bool> ExistsActiveForSolicitudHoraExtraAsync(int solicitudHoraExtraId, CancellationToken cancellationToken);
    Task<bool> ExistsActiveDebitoForSolicitudUsoAsync(int solicitudUsoHorasCompensatoriasId, CancellationToken cancellationToken);
    Task<MovimientoBancoHoras?> GetActiveDebitoBySolicitudUsoAsync(int solicitudUsoHorasCompensatoriasId, CancellationToken cancellationToken);
    Task<bool> ExistsReversionForMovimientoAsync(int movimientoId, CancellationToken cancellationToken);
}
