using Application.Reportes;

namespace Application.Common.Contracts;

public interface IReporteQueries
{
    Task<ReporteResumenDto> GetResumenAsync(ReporteFiltro filtro, CancellationToken cancellationToken);
    Task<List<ReporteHorasPeriodoDto>> GetHorasPorPeriodoAsync(ReporteFiltro filtro, AgrupacionReporte agrupacion, CancellationToken cancellationToken);
    Task<List<ReporteHorasSectorDto>> GetHorasPorSectorAsync(ReporteFiltro filtro, CancellationToken cancellationToken);
    Task<List<ReporteHorasEmpleadoDto>> GetHorasPorEmpleadoAsync(ReporteFiltro filtro, int limite, CancellationToken cancellationToken);
    Task<List<ReporteSolicitudesEstadoDto>> GetSolicitudesPorEstadoAsync(ReporteFiltro filtro, CancellationToken cancellationToken);
    Task<ReporteCompensacionDto> GetSolicitudesPorCompensacionAsync(ReporteFiltro filtro, CancellationToken cancellationToken);
    Task<List<ReporteBancoSectorDto>> GetBancoPorSectorAsync(ReporteFiltro filtro, CancellationToken cancellationToken);
    Task<List<ReporteBancoEmpleadoDto>> GetBancoPorEmpleadoAsync(ReporteFiltro filtro, int limite, CancellationToken cancellationToken);
    Task<List<ReporteMovimientoPeriodoDto>> GetMovimientosBancoPorPeriodoAsync(ReporteFiltro filtro, AgrupacionReporte agrupacion, CancellationToken cancellationToken);
    Task<List<ReporteLiquidacionPeriodoDto>> GetLiquidacionesPorPeriodoAsync(ReporteFiltro filtro, CancellationToken cancellationToken);
    Task<ReporteDetallePaginadoDto> GetDetalleAsync(ReporteFiltro filtro, int pagina, int tamanoPagina, CampoOrdenReporteDetalle campoOrden, bool descendente, CancellationToken cancellationToken);
    Task<ReporteEmpleadoDto?> GetEmpleadoAsync(int empleadoId, ReporteFiltro filtro, CancellationToken cancellationToken);
    Task<ReporteSectorDto?> GetSectorAsync(int sectorId, ReporteFiltro filtro, CancellationToken cancellationToken);
    Task<List<ReporteLiquidacionDetalleDto>> GetLiquidacionesAsync(ReporteFiltro filtro, CancellationToken cancellationToken);
    Task<List<ReporteSolicitudDetalleDto>> GetDetalleParaExportarAsync(ReporteFiltro filtro, CancellationToken cancellationToken);
}
