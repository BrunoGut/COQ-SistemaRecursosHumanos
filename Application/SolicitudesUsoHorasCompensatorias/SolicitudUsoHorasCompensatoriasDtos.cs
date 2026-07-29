using Domain.Enums;

namespace Application.SolicitudesUsoHorasCompensatorias;

public sealed record SolicitudUsoHorasCompensatoriasActor(
    int UsuarioId,
    bool EsAdministrador,
    bool EsJefeSector,
    bool EsRecursosHumanos,
    string? DireccionIp = null,
    string? UserAgent = null);

public sealed record CreateSolicitudUsoHorasCompensatoriasRequest(
    DateOnly Fecha,
    TimeOnly HoraDesde,
    TimeOnly HoraHasta,
    string Motivo,
    string? ObservacionesEmpleado);

public sealed record CreateSolicitudUsoHorasCompensatoriasAdminRequest(
    int EmpleadoId,
    DateOnly Fecha,
    TimeOnly HoraDesde,
    TimeOnly HoraHasta,
    string Motivo,
    string? ObservacionesEmpleado);

public sealed record RechazarSolicitudUsoHorasCompensatoriasRequest(string Motivo);

public sealed record CancelSolicitudUsoHorasCompensatoriasRequest(string? Motivo);

public sealed record SolicitudUsoHorasCompensatoriasEmpleadoFilter(
    DateOnly? FechaDesde,
    DateOnly? FechaHasta,
    EstadoSolicitudUsoHorasCompensatorias? Estado);

public sealed record SolicitudUsoHorasCompensatoriasJefeFilter(
    int? EmpleadoId,
    string? Legajo,
    int? SectorId,
    DateOnly? Fecha);

public sealed record SolicitudUsoHorasCompensatoriasAdminFilter(
    int? EmpleadoId,
    string? Legajo,
    int? SectorId,
    DateOnly? FechaDesde,
    DateOnly? FechaHasta,
    EstadoSolicitudUsoHorasCompensatorias? Estado);

public sealed record SolicitudUsoHorasCompensatoriasListItemDto(
    int Id,
    int EmpleadoId,
    string Empleado,
    string Legajo,
    int SectorId,
    string Sector,
    DateOnly Fecha,
    TimeOnly HoraDesde,
    TimeOnly HoraHasta,
    int CantidadMinutos,
    string Motivo,
    EstadoSolicitudUsoHorasCompensatorias Estado,
    DateTime FechaSolicitud,
    int? JefeResponsableId);

public sealed record SolicitudUsoHorasCompensatoriasDetailsDto(
    int Id,
    int EmpleadoId,
    string Empleado,
    string Legajo,
    int SectorId,
    string Sector,
    int? JefeResponsableId,
    string? JefeResponsable,
    DateOnly Fecha,
    TimeOnly HoraDesde,
    TimeOnly HoraHasta,
    int CantidadMinutos,
    string Motivo,
    string? ObservacionesEmpleado,
    EstadoSolicitudUsoHorasCompensatorias Estado,
    DateTime FechaSolicitud,
    DateTime? FechaResolucion,
    int? ResueltoPorUsuarioId,
    string? ResueltoPorUsuario,
    string? MotivoRechazo,
    DateTime? FechaCancelacion,
    int? CanceladoPorUsuarioId,
    string? CanceladoPorUsuario,
    string? MotivoCancelacion,
    int? MovimientoBancoHorasId,
    BancoMovimientoUsoHorasCompensatoriasDto? MovimientoBancoHoras,
    IReadOnlyCollection<HistorialSolicitudUsoHorasCompensatoriasDto> Historial);

public sealed record HistorialSolicitudUsoHorasCompensatoriasDto(
    int Id,
    int SolicitudUsoHorasCompensatoriasId,
    EstadoSolicitudUsoHorasCompensatorias? EstadoAnterior,
    EstadoSolicitudUsoHorasCompensatorias EstadoNuevo,
    AccionHistorialSolicitudUsoHorasCompensatorias Accion,
    int RealizadoPorUsuarioId,
    string RealizadoPorUsuario,
    DateTime FechaHora,
    string? Comentario);

public sealed record BancoMovimientoUsoHorasCompensatoriasDto(
    int Id,
    int EmpleadoId,
    TipoMovimientoBancoHoras TipoMovimiento,
    int CantidadMinutos,
    int ImpactoSaldoMinutos,
    DateTime FechaMovimiento,
    string Motivo,
    bool Anulado,
    int? MovimientoRelacionadoId);
