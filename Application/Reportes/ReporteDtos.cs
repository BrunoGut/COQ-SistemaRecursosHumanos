using Domain.Enums;

namespace Application.Reportes;

/// <summary>Filtros comunes aplicados a todas las consultas de reportes.</summary>
public sealed record ReporteFiltro(
    DateOnly? FechaDesde,
    DateOnly? FechaHasta,
    int? Anio,
    int? Mes,
    int? EmpleadoId,
    string? Legajo,
    int? SectorId,
    TipoCompensacionHoraExtra? TipoCompensacion,
    EstadoSolicitudHoraExtra? EstadoSolicitud,
    EstadoAprobacionJefeSector? EstadoAprobacionJefeSector,
    EstadoAprobacionRrhh? EstadoAprobacionRrhh,
    bool? Cumplidas,
    bool? Liquidadas,
    TipoMovimientoBancoHoras? TipoMovimientoBancoHoras);

public enum AgrupacionReporte
{
    Automatica = 1,
    Dia = 2,
    Semana = 3,
    Mes = 4
}

public enum FormatoExportacionReporte
{
    Csv = 1,
    Excel = 2
}

public enum CampoOrdenReporteDetalle
{
    Fecha = 1,
    Empleado = 2,
    Sector = 3,
    Duracion = 4,
    Estado = 5
}

public sealed record ReporteResumenDto(
    int TotalMinutosHorasExtras,
    int CantidadSolicitudes,
    int MinutosPagos,
    int SolicitudesPagasCumplidas,
    int SolicitudesPendientesLiquidacion,
    int SolicitudesLiquidadas,
    int MinutosCompensatorios,
    int SolicitudesCompensatoriasCumplidas,
    int SolicitudesPendientesAprobacionJefe,
    int SolicitudesPendientesAprobacionRrhh,
    int SolicitudesAprobadas,
    int SolicitudesRechazadas,
    int SolicitudesCanceladas,
    int SolicitudesCumplidas,
    ReporteBancoResumenDto BancoHoras,
    ReporteLiquidacionesResumenDto Liquidaciones);

public sealed record ReporteBancoResumenDto(
    int SaldoTotalMinutos,
    int CreditosMinutos,
    int DebitosMinutos,
    int AjustesPositivosMinutos,
    int AjustesNegativosMinutos);

public sealed record ReporteLiquidacionesResumenDto(
    int SolicitudesPendientesLiquidacion,
    int LiquidacionesProcesadas,
    int LiquidacionesAnuladas,
    int MinutosLiquidados);

public sealed record ReporteHorasPeriodoDto(
    string Periodo,
    DateOnly FechaDesde,
    DateOnly FechaHasta,
    int MinutosPagos,
    int MinutosCompensatorios);

public sealed record ReporteHorasSectorDto(
    int SectorId,
    string Sector,
    int CantidadSolicitudes,
    int CantidadMinutos);

public sealed record ReporteHorasEmpleadoDto(
    int EmpleadoId,
    string Empleado,
    string Legajo,
    int SectorId,
    string Sector,
    int CantidadSolicitudes,
    int CantidadMinutos);

public sealed record ReporteSolicitudesEstadoDto(
    EstadoSolicitudHoraExtra Estado,
    int CantidadSolicitudes);

public sealed record ReporteCompensacionDto(
    int SolicitudesPagas,
    int SolicitudesCompensatorias,
    int MinutosPagos,
    int MinutosCompensatorios);

public sealed record ReporteBancoSectorDto(int SectorId, string Sector, int SaldoMinutos);

public sealed record ReporteBancoEmpleadoDto(
    int EmpleadoId,
    string Empleado,
    string Legajo,
    int SectorId,
    string Sector,
    int CreditosMinutos,
    int DebitosMinutos,
    int AjustesMinutos,
    int SaldoMinutos,
    DateTime? UltimoMovimiento);

public sealed record ReporteMovimientoPeriodoDto(
    string Periodo,
    DateOnly FechaDesde,
    DateOnly FechaHasta,
    int MinutosAcreditados,
    int MinutosDebitados);

public sealed record ReporteLiquidacionPeriodoDto(
    string Periodo,
    int CantidadLiquidaciones,
    int MinutosLiquidados);

public sealed record ReporteSolicitudDetalleDto(
    int SolicitudId,
    int EmpleadoId,
    string Empleado,
    string Legajo,
    int SectorId,
    string Sector,
    DateOnly Fecha,
    TimeOnly HoraEntrada,
    TimeOnly HoraSalida,
    int CantidadMinutos,
    int? CantidadMinutosReal,
    TipoCompensacionHoraExtra TipoCompensacion,
    EstadoSolicitudHoraExtra Estado,
    EstadoAprobacionJefeSector EstadoAprobacionJefeSector,
    EstadoAprobacionRrhh EstadoAprobacionRrhh,
    bool Cumplida,
    bool Liquidada,
    string? JefeAprobador,
    string? UsuarioRrhhAprobador);

public sealed record ReporteDetallePaginadoDto(
    IReadOnlyCollection<ReporteSolicitudDetalleDto> Elementos,
    int TotalRegistros,
    int Pagina,
    int TamanoPagina);

public sealed record ReporteEmpleadoDto(
    int EmpleadoId,
    string Empleado,
    string Legajo,
    int SectorId,
    string Sector,
    int CantidadSolicitudes,
    int TotalMinutosHorasExtras,
    int MinutosPagos,
    int MinutosCompensatorios,
    int SolicitudesRechazadas,
    int SolicitudesCanceladas,
    int SolicitudesCumplidas,
    int SaldoBancoMinutos,
    int CreditosBancoMinutos,
    int DebitosBancoMinutos,
    int MinutosLiquidados);

public sealed record ReporteSectorDto(
    int SectorId,
    string Sector,
    int CantidadEmpleados,
    int CantidadSolicitudes,
    int TotalMinutosHorasExtras,
    int MinutosPagos,
    int MinutosCompensatorios,
    int MinutosLiquidados,
    int SaldoBancoMinutos,
    int SolicitudesAprobadas,
    int SolicitudesRechazadas);

public sealed record ReporteLiquidacionDetalleDto(
    int LiquidacionId,
    string Periodo,
    int SolicitudId,
    int EmpleadoId,
    string Empleado,
    string Legajo,
    int SectorId,
    string Sector,
    int CantidadMinutos,
    EstadoLiquidacionHoraExtra Estado,
    DateTime? FechaProcesamiento,
    string? ProcesadoPor);

public sealed record ReporteArchivoDto(byte[] Contenido, string ContentType, string NombreArchivo);
