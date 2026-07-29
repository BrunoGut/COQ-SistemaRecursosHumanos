namespace Application.Reportes;

public interface IReporteService
{
    Task<ReporteResumenDto> GetResumenAsync(ReporteFiltro filtro, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<ReporteHorasPeriodoDto>> GetHorasPorPeriodoAsync(ReporteFiltro filtro, AgrupacionReporte agrupacion, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<ReporteHorasSectorDto>> GetHorasPorSectorAsync(ReporteFiltro filtro, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<ReporteHorasEmpleadoDto>> GetHorasPorEmpleadoAsync(ReporteFiltro filtro, int? limite, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<ReporteSolicitudesEstadoDto>> GetSolicitudesPorEstadoAsync(ReporteFiltro filtro, CancellationToken cancellationToken);
    Task<ReporteCompensacionDto> GetSolicitudesPorCompensacionAsync(ReporteFiltro filtro, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<ReporteBancoSectorDto>> GetBancoPorSectorAsync(ReporteFiltro filtro, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<ReporteBancoEmpleadoDto>> GetBancoPorEmpleadoAsync(ReporteFiltro filtro, int? limite, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<ReporteMovimientoPeriodoDto>> GetMovimientosBancoPorPeriodoAsync(ReporteFiltro filtro, AgrupacionReporte agrupacion, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<ReporteLiquidacionPeriodoDto>> GetLiquidacionesPorPeriodoAsync(ReporteFiltro filtro, CancellationToken cancellationToken);
    Task<ReporteDetallePaginadoDto> GetDetalleAsync(ReporteFiltro filtro, int? pagina, int? tamanoPagina, CampoOrdenReporteDetalle campoOrden, bool descendente, CancellationToken cancellationToken);
    Task<ReporteEmpleadoDto?> GetEmpleadoAsync(int empleadoId, ReporteFiltro filtro, CancellationToken cancellationToken);
    Task<ReporteSectorDto?> GetSectorAsync(int sectorId, ReporteFiltro filtro, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<ReporteLiquidacionDetalleDto>> GetLiquidacionesAsync(ReporteFiltro filtro, CancellationToken cancellationToken);
    Task<ReporteArchivoDto> ExportDetalleAsync(ReporteFiltro filtro, FormatoExportacionReporte formato, CancellationToken cancellationToken);
}
