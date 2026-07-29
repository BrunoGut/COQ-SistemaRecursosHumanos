using Application.Common.Security;
using Application.Reportes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TemplateAPI.Controllers;

[ApiController]
[Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
[Route("api/reportes")]
public sealed class ReportesController : ControllerBase
{
    private readonly IReporteService _reportes;

    public ReportesController(IReporteService reportes)
    {
        _reportes = reportes;
    }

    /// <summary>Obtiene los indicadores principales del tablero de reportes.</summary>
    [HttpGet("resumen")]
    public Task<ReporteResumenDto> GetResumen([FromQuery] ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        return _reportes.GetResumenAsync(filtro, cancellationToken);
    }

    /// <summary>Obtiene las horas extras realizadas agrupadas por dia, semana o mes.</summary>
    [HttpGet("horas-por-periodo")]
    public Task<IReadOnlyCollection<ReporteHorasPeriodoDto>> GetHorasPorPeriodo(
        [FromQuery] ReporteFiltro filtro,
        [FromQuery] AgrupacionReporte agrupacion = AgrupacionReporte.Automatica,
        CancellationToken cancellationToken = default)
    {
        return _reportes.GetHorasPorPeriodoAsync(filtro, agrupacion, cancellationToken);
    }

    /// <summary>Obtiene las horas extras cumplidas agrupadas por sector.</summary>
    [HttpGet("horas-por-sector")]
    public Task<IReadOnlyCollection<ReporteHorasSectorDto>> GetHorasPorSector([FromQuery] ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        return _reportes.GetHorasPorSectorAsync(filtro, cancellationToken);
    }

    /// <summary>Obtiene el ranking de empleados con mayor cantidad de horas extras.</summary>
    [HttpGet("horas-por-empleado")]
    public Task<IReadOnlyCollection<ReporteHorasEmpleadoDto>> GetHorasPorEmpleado(
        [FromQuery] ReporteFiltro filtro,
        [FromQuery] int? limite,
        CancellationToken cancellationToken)
    {
        return _reportes.GetHorasPorEmpleadoAsync(filtro, limite, cancellationToken);
    }

    /// <summary>Obtiene la distribucion de solicitudes por estado.</summary>
    [HttpGet("solicitudes-por-estado")]
    public Task<IReadOnlyCollection<ReporteSolicitudesEstadoDto>> GetSolicitudesPorEstado([FromQuery] ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        return _reportes.GetSolicitudesPorEstadoAsync(filtro, cancellationToken);
    }

    /// <summary>Obtiene la proporcion entre solicitudes pagas y compensatorias cumplidas.</summary>
    [HttpGet("solicitudes-por-compensacion")]
    public Task<ReporteCompensacionDto> GetSolicitudesPorCompensacion([FromQuery] ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        return _reportes.GetSolicitudesPorCompensacionAsync(filtro, cancellationToken);
    }

    /// <summary>Obtiene el saldo vigente del banco de horas agrupado por sector.</summary>
    [HttpGet("banco-por-sector")]
    public Task<IReadOnlyCollection<ReporteBancoSectorDto>> GetBancoPorSector([FromQuery] ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        return _reportes.GetBancoPorSectorAsync(filtro, cancellationToken);
    }

    /// <summary>Obtiene los empleados con mayor saldo de banco de horas.</summary>
    [HttpGet("banco-por-empleado")]
    public Task<IReadOnlyCollection<ReporteBancoEmpleadoDto>> GetBancoPorEmpleado(
        [FromQuery] ReporteFiltro filtro,
        [FromQuery] int? limite,
        CancellationToken cancellationToken)
    {
        return _reportes.GetBancoPorEmpleadoAsync(filtro, limite, cancellationToken);
    }

    /// <summary>Obtiene creditos y debitos del banco de horas agrupados por periodo.</summary>
    [HttpGet("movimientos-banco-por-periodo")]
    public Task<IReadOnlyCollection<ReporteMovimientoPeriodoDto>> GetMovimientosBancoPorPeriodo(
        [FromQuery] ReporteFiltro filtro,
        [FromQuery] AgrupacionReporte agrupacion = AgrupacionReporte.Automatica,
        CancellationToken cancellationToken = default)
    {
        return _reportes.GetMovimientosBancoPorPeriodoAsync(filtro, agrupacion, cancellationToken);
    }

    /// <summary>Obtiene las liquidaciones procesadas agrupadas por periodo de liquidacion.</summary>
    [HttpGet("liquidaciones-por-periodo")]
    public Task<IReadOnlyCollection<ReporteLiquidacionPeriodoDto>> GetLiquidacionesPorPeriodo([FromQuery] ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        return _reportes.GetLiquidacionesPorPeriodoAsync(filtro, cancellationToken);
    }

    /// <summary>Obtiene la tabla paginada y ordenable de solicitudes utilizada por el tablero.</summary>
    [HttpGet("detalle")]
    public Task<ReporteDetallePaginadoDto> GetDetalle(
        [FromQuery] ReporteFiltro filtro,
        [FromQuery] int? pagina,
        [FromQuery] int? tamanoPagina,
        [FromQuery] CampoOrdenReporteDetalle campoOrden = CampoOrdenReporteDetalle.Fecha,
        [FromQuery] bool descendente = true,
        CancellationToken cancellationToken = default)
    {
        return _reportes.GetDetalleAsync(filtro, pagina, tamanoPagina, campoOrden, descendente, cancellationToken);
    }

    /// <summary>Obtiene el reporte consolidado de un empleado.</summary>
    [HttpGet("empleados/{empleadoId:int}")]
    public async Task<ActionResult<ReporteEmpleadoDto>> GetEmpleado(int empleadoId, [FromQuery] ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        var reporte = await _reportes.GetEmpleadoAsync(empleadoId, filtro, cancellationToken);
        return reporte is null ? NotFound() : Ok(reporte);
    }

    /// <summary>Obtiene el reporte consolidado de un sector.</summary>
    [HttpGet("sectores/{sectorId:int}")]
    public async Task<ActionResult<ReporteSectorDto>> GetSector(int sectorId, [FromQuery] ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        var reporte = await _reportes.GetSectorAsync(sectorId, filtro, cancellationToken);
        return reporte is null ? NotFound() : Ok(reporte);
    }

    /// <summary>Obtiene el detalle de liquidaciones que cumplen los filtros indicados.</summary>
    [HttpGet("liquidaciones")]
    public Task<IReadOnlyCollection<ReporteLiquidacionDetalleDto>> GetLiquidaciones([FromQuery] ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        return _reportes.GetLiquidacionesAsync(filtro, cancellationToken);
    }

    /// <summary>Exporta el reporte consolidado respetando los mismos filtros y permisos del tablero.</summary>
    [HttpGet("exportar")]
    public async Task<FileContentResult> Exportar(
        [FromQuery] ReporteFiltro filtro,
        [FromQuery] FormatoExportacionReporte formato = FormatoExportacionReporte.Excel,
        CancellationToken cancellationToken = default)
    {
        var archivo = await _reportes.ExportDetalleAsync(filtro, formato, cancellationToken);
        return File(archivo.Contenido, archivo.ContentType, archivo.NombreArchivo);
    }
}
