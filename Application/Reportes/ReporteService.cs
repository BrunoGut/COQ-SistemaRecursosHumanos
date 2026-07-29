using Application.Common.Contracts;
using Application.Common.Exceptions;

namespace Application.Reportes;

internal sealed class ReporteService : IReporteService
{
    private const int DefaultPageSize = 50;
    private const int MaxPageSize = 200;
    private const int DefaultRankingLimit = 10;
    private const int MaxRankingLimit = 100;
    private const int MaxExportRows = 100_000;

    private readonly IReporteQueries _queries;

    public ReporteService(IReporteQueries queries)
    {
        _queries = queries;
    }

    public Task<ReporteResumenDto> GetResumenAsync(ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        ValidateFilter(filtro);
        return _queries.GetResumenAsync(filtro, cancellationToken);
    }

    public Task<IReadOnlyCollection<ReporteHorasPeriodoDto>> GetHorasPorPeriodoAsync(ReporteFiltro filtro, AgrupacionReporte agrupacion, CancellationToken cancellationToken)
    {
        ValidateFilter(filtro);
        return AsReadOnlyCollectionAsync(_queries.GetHorasPorPeriodoAsync(filtro, ResolveAgrupacion(filtro, agrupacion), cancellationToken));
    }

    public Task<IReadOnlyCollection<ReporteHorasSectorDto>> GetHorasPorSectorAsync(ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        ValidateFilter(filtro);
        return AsReadOnlyCollectionAsync(_queries.GetHorasPorSectorAsync(filtro, cancellationToken));
    }

    public Task<IReadOnlyCollection<ReporteHorasEmpleadoDto>> GetHorasPorEmpleadoAsync(ReporteFiltro filtro, int? limite, CancellationToken cancellationToken)
    {
        ValidateFilter(filtro);
        return AsReadOnlyCollectionAsync(_queries.GetHorasPorEmpleadoAsync(filtro, NormalizeLimit(limite), cancellationToken));
    }

    public Task<IReadOnlyCollection<ReporteSolicitudesEstadoDto>> GetSolicitudesPorEstadoAsync(ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        ValidateFilter(filtro);
        return AsReadOnlyCollectionAsync(_queries.GetSolicitudesPorEstadoAsync(filtro, cancellationToken));
    }

    public Task<ReporteCompensacionDto> GetSolicitudesPorCompensacionAsync(ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        ValidateFilter(filtro);
        return _queries.GetSolicitudesPorCompensacionAsync(filtro, cancellationToken);
    }

    public Task<IReadOnlyCollection<ReporteBancoSectorDto>> GetBancoPorSectorAsync(ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        ValidateFilter(filtro);
        return AsReadOnlyCollectionAsync(_queries.GetBancoPorSectorAsync(filtro, cancellationToken));
    }

    public Task<IReadOnlyCollection<ReporteBancoEmpleadoDto>> GetBancoPorEmpleadoAsync(ReporteFiltro filtro, int? limite, CancellationToken cancellationToken)
    {
        ValidateFilter(filtro);
        return AsReadOnlyCollectionAsync(_queries.GetBancoPorEmpleadoAsync(filtro, NormalizeLimit(limite), cancellationToken));
    }

    public Task<IReadOnlyCollection<ReporteMovimientoPeriodoDto>> GetMovimientosBancoPorPeriodoAsync(ReporteFiltro filtro, AgrupacionReporte agrupacion, CancellationToken cancellationToken)
    {
        ValidateFilter(filtro);
        return AsReadOnlyCollectionAsync(_queries.GetMovimientosBancoPorPeriodoAsync(filtro, ResolveAgrupacion(filtro, agrupacion), cancellationToken));
    }

    public Task<IReadOnlyCollection<ReporteLiquidacionPeriodoDto>> GetLiquidacionesPorPeriodoAsync(ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        ValidateFilter(filtro);
        return AsReadOnlyCollectionAsync(_queries.GetLiquidacionesPorPeriodoAsync(filtro, cancellationToken));
    }

    public Task<ReporteDetallePaginadoDto> GetDetalleAsync(ReporteFiltro filtro, int? pagina, int? tamanoPagina, CampoOrdenReporteDetalle campoOrden, bool descendente, CancellationToken cancellationToken)
    {
        ValidateFilter(filtro);
        var normalizedPage = pagina.GetValueOrDefault(1);
        if (normalizedPage < 1)
        {
            throw new ApplicationValidationException("La pagina debe ser mayor o igual a uno.");
        }

        var normalizedSize = tamanoPagina.GetValueOrDefault(DefaultPageSize);
        if (normalizedSize is < 1 or > MaxPageSize)
        {
            throw new ApplicationValidationException($"El tamano de pagina debe estar entre 1 y {MaxPageSize}.");
        }

        return _queries.GetDetalleAsync(filtro, normalizedPage, normalizedSize, campoOrden, descendente, cancellationToken);
    }

    public Task<ReporteEmpleadoDto?> GetEmpleadoAsync(int empleadoId, ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        ValidateFilter(filtro);
        if (empleadoId <= 0)
        {
            throw new ApplicationValidationException("El empleado es obligatorio.");
        }

        return _queries.GetEmpleadoAsync(empleadoId, filtro, cancellationToken);
    }

    public Task<ReporteSectorDto?> GetSectorAsync(int sectorId, ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        ValidateFilter(filtro);
        if (sectorId <= 0)
        {
            throw new ApplicationValidationException("El sector es obligatorio.");
        }

        return _queries.GetSectorAsync(sectorId, filtro, cancellationToken);
    }

    public Task<IReadOnlyCollection<ReporteLiquidacionDetalleDto>> GetLiquidacionesAsync(ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        ValidateFilter(filtro);
        return AsReadOnlyCollectionAsync(_queries.GetLiquidacionesAsync(filtro, cancellationToken));
    }

    public async Task<ReporteArchivoDto> ExportDetalleAsync(ReporteFiltro filtro, FormatoExportacionReporte formato, CancellationToken cancellationToken)
    {
        ValidateFilter(filtro);
        var detalle = await _queries.GetDetalleParaExportarAsync(filtro, cancellationToken);
        if (detalle.Count > MaxExportRows)
        {
            throw new ApplicationValidationException($"La exportacion supera el maximo de {MaxExportRows:N0} registros. Acote los filtros.");
        }

        if (formato == FormatoExportacionReporte.Csv)
        {
            return ReporteExportador.CreateCsv(detalle);
        }

        if (formato != FormatoExportacionReporte.Excel)
        {
            throw new ArgumentOutOfRangeException(nameof(formato));
        }

        var agrupacion = ResolveAgrupacion(filtro, AgrupacionReporte.Automatica);
        var resumen = await _queries.GetResumenAsync(filtro, cancellationToken);
        var horasPorPeriodo = await _queries.GetHorasPorPeriodoAsync(filtro, agrupacion, cancellationToken);
        var horasPorSector = await _queries.GetHorasPorSectorAsync(filtro, cancellationToken);
        var horasPorEmpleado = await _queries.GetHorasPorEmpleadoAsync(filtro, MaxRankingLimit, cancellationToken);
        var solicitudesPorEstado = await _queries.GetSolicitudesPorEstadoAsync(filtro, cancellationToken);
        var compensacion = await _queries.GetSolicitudesPorCompensacionAsync(filtro, cancellationToken);
        var bancoPorSector = await _queries.GetBancoPorSectorAsync(filtro, cancellationToken);
        var bancoPorEmpleado = await _queries.GetBancoPorEmpleadoAsync(filtro, MaxRankingLimit, cancellationToken);
        var movimientosBancoPorPeriodo = await _queries.GetMovimientosBancoPorPeriodoAsync(filtro, agrupacion, cancellationToken);
        var liquidacionesPorPeriodo = await _queries.GetLiquidacionesPorPeriodoAsync(filtro, cancellationToken);
        var liquidaciones = await _queries.GetLiquidacionesAsync(filtro, cancellationToken);

        if (liquidaciones.Count > MaxExportRows)
        {
            throw new ApplicationValidationException($"La exportacion de liquidaciones supera el maximo de {MaxExportRows:N0} registros. Acote los filtros.");
        }

        var datos = new ReporteExportacionDatos(
            resumen,
            detalle,
            horasPorPeriodo,
            horasPorSector,
            horasPorEmpleado,
            solicitudesPorEstado,
            compensacion,
            bancoPorSector,
            bancoPorEmpleado,
            movimientosBancoPorPeriodo,
            liquidacionesPorPeriodo,
            liquidaciones);

        return ReporteExportador.CreateExcel(datos, filtro);
    }

    private static int NormalizeLimit(int? limit)
    {
        var normalized = limit.GetValueOrDefault(DefaultRankingLimit);
        if (normalized is < 1 or > MaxRankingLimit)
        {
            throw new ApplicationValidationException($"El limite debe estar entre 1 y {MaxRankingLimit}.");
        }

        return normalized;
    }

    private static async Task<IReadOnlyCollection<T>> AsReadOnlyCollectionAsync<T>(Task<List<T>> task)
    {
        return await task;
    }

    private static AgrupacionReporte ResolveAgrupacion(ReporteFiltro filtro, AgrupacionReporte agrupacion)
    {
        if (agrupacion != AgrupacionReporte.Automatica)
        {
            return agrupacion;
        }

        if (!filtro.FechaDesde.HasValue || !filtro.FechaHasta.HasValue)
        {
            return AgrupacionReporte.Mes;
        }

        var days = filtro.FechaHasta.Value.DayNumber - filtro.FechaDesde.Value.DayNumber + 1;
        return days switch
        {
            <= 31 => AgrupacionReporte.Dia,
            <= 180 => AgrupacionReporte.Semana,
            _ => AgrupacionReporte.Mes
        };
    }

    private static void ValidateFilter(ReporteFiltro filtro)
    {
        if (filtro.FechaDesde.HasValue && filtro.FechaHasta.HasValue && filtro.FechaDesde > filtro.FechaHasta)
        {
            throw new ApplicationValidationException("La fecha desde no puede ser posterior a la fecha hasta.");
        }

        if (filtro.Anio.HasValue && filtro.Anio.Value is < 2000 or > 9999)
        {
            throw new ApplicationValidationException("El ano debe estar entre 2000 y 9999.");
        }

        if (filtro.Mes.HasValue && filtro.Mes.Value is < 1 or > 12)
        {
            throw new ApplicationValidationException("El mes debe estar entre 1 y 12.");
        }

        if (filtro.Mes.HasValue && !filtro.Anio.HasValue)
        {
            throw new ApplicationValidationException("Debe indicar el ano cuando filtra por mes.");
        }
    }
}
