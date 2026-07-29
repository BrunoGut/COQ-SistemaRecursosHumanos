using Domain.Enums;

namespace Application.SolicitudesHorasExtras;

public sealed record SolicitudHoraExtraActor(
    int UsuarioId,
    bool EsAdministrador,
    bool EsJefeSector,
    bool EsRecursosHumanos);

public sealed record CreateSolicitudHoraExtraRequest(
    DateOnly Fecha,
    TimeOnly HoraEntrada,
    TimeOnly HoraSalida,
    string DescripcionTareas,
    TipoCompensacionHoraExtra TipoCompensacion,
    string? ObservacionesEmpleado);

public sealed record CreateSolicitudHoraExtraAdminRequest(
    int EmpleadoId,
    DateOnly Fecha,
    TimeOnly HoraEntrada,
    TimeOnly HoraSalida,
    string DescripcionTareas,
    TipoCompensacionHoraExtra TipoCompensacion,
    string? ObservacionesEmpleado);

public sealed record UpdateSolicitudHoraExtraRequest(
    DateOnly Fecha,
    TimeOnly HoraEntrada,
    TimeOnly HoraSalida,
    string DescripcionTareas,
    TipoCompensacionHoraExtra TipoCompensacion,
    string? ObservacionesEmpleado);

public sealed record CancelSolicitudHoraExtraRequest(string? Motivo);

public sealed record ResolverAprobacionSolicitudHoraExtraRequest(bool Aprobada, string? MotivoRechazo);

public sealed record RechazarSolicitudHoraExtraRequest(string Motivo);

public sealed record MarcarSolicitudHoraExtraCumplidaRequest(
    TimeOnly? HoraEntradaReal,
    TimeOnly? HoraSalidaReal,
    string? Comentario);

public sealed record SolicitudHoraExtraEmpleadoFilter(
    DateOnly? FechaDesde,
    DateOnly? FechaHasta,
    EstadoSolicitudHoraExtra? Estado,
    TipoCompensacionHoraExtra? TipoCompensacion,
    int? SectorId,
    EstadoAprobacionJefeSector? EstadoAprobacionJefeSector,
    EstadoAprobacionRrhh? EstadoAprobacionRrhh);

public sealed record SolicitudHoraExtraJefeSectorFilter(
    int? EmpleadoId,
    string? Legajo,
    DateOnly? Fecha,
    int? SectorId,
    TipoCompensacionHoraExtra? TipoCompensacion);

public sealed record SolicitudHoraExtraRrhhFilter(
    int? EmpleadoId,
    string? Legajo,
    int? SectorId,
    int? JefeSectorAprobadorId,
    DateOnly? Fecha,
    TipoCompensacionHoraExtra? TipoCompensacion,
    DateOnly? FechaAprobacionJefeSector);

public sealed record SolicitudHoraExtraAdminFilter(
    int? EmpleadoId,
    string? Legajo,
    int? SectorId,
    int? JefeSectorAprobadorId,
    int? UsuarioRrhhAprobadorId,
    DateOnly? Fecha,
    EstadoSolicitudHoraExtra? Estado,
    TipoCompensacionHoraExtra? TipoCompensacion,
    EstadoAprobacionJefeSector? EstadoAprobacionJefeSector,
    EstadoAprobacionRrhh? EstadoAprobacionRrhh,
    DateOnly? FechaSolicitud,
    DateOnly? FechaAprobacionJefeSector,
    DateOnly? FechaAprobacionRrhh);

public sealed record HistorialSolicitudHoraExtraFilter(
    int? EmpleadoId,
    int? RealizadoPorUsuarioId,
    DateOnly? FechaDesde,
    DateOnly? FechaHasta,
    AccionHistorialSolicitudHoraExtra? Accion,
    EstadoSolicitudHoraExtra? EstadoAnterior,
    EstadoSolicitudHoraExtra? EstadoNuevo);

public sealed record HistorialSolicitudHoraExtraPagination(
    int? Pagina,
    int? TamanoPagina,
    int? Limite = null);

public sealed record SolicitudHoraExtraListItemDto(
    int Id,
    int EmpleadoId,
    string Empleado,
    string Legajo,
    int SectorId,
    string Sector,
    DateOnly Fecha,
    TimeOnly HoraEntrada,
    TimeOnly HoraSalida,
    int CantidadMinutos,
    TipoCompensacionHoraExtra TipoCompensacion,
    EstadoSolicitudHoraExtra Estado,
    EstadoAprobacionJefeSector EstadoAprobacionJefeSector,
    EstadoAprobacionRrhh EstadoAprobacionRrhh,
    DateTime FechaSolicitud);

public sealed record SolicitudHoraExtraDetailsDto(
    int Id,
    int EmpleadoId,
    string Empleado,
    string Legajo,
    int SectorId,
    string Sector,
    int? JefeSectorAprobadorId,
    string? JefeSectorAprobador,
    EstadoAprobacionJefeSector EstadoAprobacionJefeSector,
    DateTime? FechaAprobacionJefeSector,
    string? MotivoRechazoJefeSector,
    int? UsuarioRrhhAprobadorId,
    string? UsuarioRrhhAprobador,
    EstadoAprobacionRrhh EstadoAprobacionRrhh,
    DateTime? FechaAprobacionRrhh,
    string? MotivoRechazoRrhh,
    DateOnly Fecha,
    TimeOnly HoraEntrada,
    TimeOnly HoraSalida,
    int CantidadMinutos,
    string DescripcionTareas,
    TipoCompensacionHoraExtra TipoCompensacion,
    EstadoSolicitudHoraExtra Estado,
    string? ObservacionesEmpleado,
    DateTime FechaSolicitud,
    DateTime? FechaCancelacion,
    int? CanceladoPorUsuarioId,
    string? CanceladoPorUsuario,
    string? MotivoCancelacion,
    TimeOnly? HoraEntradaReal,
    TimeOnly? HoraSalidaReal,
    int? CantidadMinutosReal,
    DateTime? FechaCumplimiento,
    int? CumplimientoConfirmadoPorUsuarioId,
    string? CumplimientoConfirmadoPorUsuario,
    IReadOnlyCollection<HistorialSolicitudHoraExtraDto> Historial);

public sealed record HistorialSolicitudHoraExtraDto(
    int Id,
    int SolicitudHoraExtraId,
    int EmpleadoId,
    string Empleado,
    EstadoSolicitudHoraExtra? EstadoAnterior,
    EstadoSolicitudHoraExtra EstadoNuevo,
    AccionHistorialSolicitudHoraExtra Accion,
    int RealizadoPorUsuarioId,
    string RealizadoPorUsuario,
    DateTime FechaHora,
    string? Comentario);
