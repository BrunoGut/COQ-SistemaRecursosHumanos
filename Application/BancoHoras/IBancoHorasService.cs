namespace Application.BancoHoras;

public interface IBancoHorasService
{
    Task<BancoHorasSaldoDto> GetMySaldoAsync(BancoHorasActor actor, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<BancoHorasMovimientoListItemDto>> ListMyMovimientosAsync(BancoHorasMovimientoFilter filter, BancoHorasActor actor, CancellationToken cancellationToken);
    Task<BancoHorasSaldoDto> GetSaldoEmpleadoAsync(BancoHorasEmpleadoSaldoFilter filter, BancoHorasActor actor, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<BancoHorasSaldoDto>> ListSaldosAsync(BancoHorasSaldoFilter filter, BancoHorasActor actor, CancellationToken cancellationToken);
    Task<BancoHorasMovimientoDetailsDto> RegistrarAjustePositivoAsync(RegistrarAjusteBancoHorasRequest request, BancoHorasActor actor, CancellationToken cancellationToken);
    Task<BancoHorasMovimientoDetailsDto> RegistrarAjusteNegativoAsync(RegistrarAjusteBancoHorasRequest request, BancoHorasActor actor, CancellationToken cancellationToken);
    Task<BancoHorasMovimientoDetailsDto> RegistrarSaldoInicialAsync(RegistrarSaldoInicialBancoHorasRequest request, BancoHorasActor actor, CancellationToken cancellationToken);
    Task AnularMovimientoAsync(int id, AnularMovimientoBancoHorasRequest request, BancoHorasActor actor, CancellationToken cancellationToken);
    Task<BancoHorasMovimientoDetailsDto> GetMovimientoAsync(int id, BancoHorasActor actor, CancellationToken cancellationToken);
}
