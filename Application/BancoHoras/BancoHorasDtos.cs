using Domain.Enums;

namespace Application.BancoHoras;

public sealed record BancoHorasActor(
    int UsuarioId,
    bool EsAdministrador,
    bool EsJefeSector,
    bool EsRecursosHumanos);

public enum EstadoSaldoBancoHoras
{
    Positivo = 1,
    Cero = 2,
    Negativo = 3
}

public sealed record BancoHorasEmpleadoSaldoFilter(int? EmpleadoId, string? Legajo);

public sealed record BancoHorasSaldoFilter(
    int? SectorId,
    int? EmpleadoId,
    string? Legajo,
    EstadoSaldoBancoHoras? EstadoSaldo);

public sealed record BancoHorasMovimientoFilter(
    DateTime? FechaDesde,
    DateTime? FechaHasta,
    TipoMovimientoBancoHoras? TipoMovimiento,
    int? SolicitudHoraExtraId,
    int? SolicitudUsoHorasCompensatoriasId,
    bool? Anulado);

public sealed record RegistrarAjusteBancoHorasRequest(
    int EmpleadoId,
    int CantidadMinutos,
    string Motivo,
    string? Observaciones,
    bool PermitirSaldoNegativo = false);

public sealed record RegistrarSaldoInicialBancoHorasRequest(
    int EmpleadoId,
    int CantidadMinutos,
    string Motivo,
    string? Observaciones,
    bool PermitirSaldoNegativo = false);

public sealed record AnularMovimientoBancoHorasRequest(string Motivo);

public sealed record BancoHorasSaldoDto(
    int EmpleadoId,
    string Empleado,
    string Legajo,
    int SectorId,
    string Sector,
    int SaldoTotalMinutos,
    string SaldoHorasYMinutos,
    int CreditosAcumuladosMinutos,
    int DebitosAcumuladosMinutos);

public sealed record BancoHorasMovimientoListItemDto(
    int Id,
    int EmpleadoId,
    string Empleado,
    string Legajo,
    TipoMovimientoBancoHoras TipoMovimiento,
    int CantidadMinutos,
    int ImpactoSaldoMinutos,
    DateTime FechaMovimiento,
    string Motivo,
    bool Anulado,
    int? SolicitudHoraExtraId,
    int? SolicitudUsoHorasCompensatoriasId,
    int? MovimientoRelacionadoId);

public sealed record BancoHorasMovimientoDetailsDto(
    int Id,
    int EmpleadoId,
    string Empleado,
    string Legajo,
    int SectorId,
    string Sector,
    TipoMovimientoBancoHoras TipoMovimiento,
    int CantidadMinutos,
    int ImpactoSaldoMinutos,
    DateTime FechaMovimiento,
    string Motivo,
    string? Observaciones,
    int CreadoPorUsuarioId,
    string CreadoPorUsuario,
    DateTime FechaCreacion,
    bool Anulado,
    int? AnuladoPorUsuarioId,
    string? AnuladoPorUsuario,
    DateTime? FechaAnulacion,
    string? MotivoAnulacion,
    int? SolicitudHoraExtraId,
    int? SolicitudUsoHorasCompensatoriasId,
    int? MovimientoRelacionadoId);
