using Domain.Enums;

namespace Application.LiquidacionesHorasExtras;

public sealed record LiquidacionHoraExtraActor(
    int UsuarioId,
    bool EsAdministrador,
    bool EsJefeSector,
    bool EsRecursosHumanos);

public sealed record SolicitudPendienteLiquidacionHoraExtraFilter(
    int? EmpleadoId,
    string? Legajo,
    int? SectorId,
    string? Periodo,
    DateOnly? FechaCumplimientoDesde,
    DateOnly? FechaCumplimientoHasta,
    int? JefeResponsableId);

public sealed record CreateLiquidacionHoraExtraRequest(
    int SolicitudHoraExtraId,
    string Periodo,
    string? Observaciones);

public sealed record ProcesarLiquidacionHoraExtraRequest(
    string Periodo,
    string? Observaciones);

public sealed record ProcesarLiquidacionesHorasExtrasRequest(
    IReadOnlyCollection<int> SolicitudHoraExtraIds,
    string Periodo,
    string? Observaciones);

public sealed record AnularLiquidacionHoraExtraRequest(string Motivo);

public sealed record LiquidacionHoraExtraFilter(
    int? EmpleadoId,
    string? Legajo,
    int? SectorId,
    string? Periodo,
    EstadoLiquidacionHoraExtra? Estado,
    DateOnly? FechaProcesamientoDesde,
    DateOnly? FechaProcesamientoHasta,
    int? ProcesadoPorUsuarioId);

public sealed record LiquidacionHoraExtraExportFilter(string Periodo, EstadoLiquidacionHoraExtra? Estado);

public sealed record LiquidacionHoraExtraEmpleadoFilter(
    string? Periodo,
    EstadoLiquidacionHoraExtra? Estado);

public sealed record SolicitudPendienteLiquidacionHoraExtraDto(
    int SolicitudHoraExtraId,
    int EmpleadoId,
    string Empleado,
    string Legajo,
    int SectorId,
    string Sector,
    DateOnly Fecha,
    DateTime? FechaCumplimiento,
    int CantidadMinutos,
    int? CantidadMinutosReal,
    int MinutosALiquidar,
    int? JefeResponsableId,
    string? JefeResponsable);

public sealed record LiquidacionHoraExtraListItemDto(
    int Id,
    int SolicitudHoraExtraId,
    int EmpleadoId,
    string Empleado,
    string Legajo,
    int SectorId,
    string Sector,
    string Periodo,
    int CantidadMinutos,
    EstadoLiquidacionHoraExtra Estado,
    DateTime? FechaProcesamiento,
    int? ProcesadoPorUsuarioId,
    string? ProcesadoPorUsuario);

public sealed record LiquidacionHoraExtraDetailsDto(
    int Id,
    int SolicitudHoraExtraId,
    int EmpleadoId,
    string Empleado,
    string Legajo,
    int SectorId,
    string Sector,
    string Periodo,
    int CantidadMinutos,
    EstadoLiquidacionHoraExtra Estado,
    DateTime? FechaProcesamiento,
    int? ProcesadoPorUsuarioId,
    string? ProcesadoPorUsuario,
    string? Observaciones,
    DateTime FechaCreacion,
    int CreadoPorUsuarioId,
    string CreadoPorUsuario,
    DateTime? FechaAnulacion,
    int? AnuladoPorUsuarioId,
    string? AnuladoPorUsuario,
    string? MotivoAnulacion,
    LiquidacionSolicitudHoraExtraDto Solicitud);

public sealed record LiquidacionSolicitudHoraExtraDto(
    int Id,
    DateOnly Fecha,
    TimeOnly HoraEntrada,
    TimeOnly HoraSalida,
    int CantidadMinutos,
    TimeOnly? HoraEntradaReal,
    TimeOnly? HoraSalidaReal,
    int? CantidadMinutosReal,
    TipoCompensacionHoraExtra TipoCompensacion,
    EstadoSolicitudHoraExtra Estado,
    DateTime? FechaCumplimiento);
