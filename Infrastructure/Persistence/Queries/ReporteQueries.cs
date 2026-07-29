using Application.Common.Contracts;
using Application.Reportes;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Queries;

/// <summary>
/// Consultas de solo lectura para el tablero de reportes. Todas las lecturas se
/// proyectan y se ejecutan sin seguimiento para no afectar las operaciones del dominio.
/// </summary>
internal sealed class ReporteQueries : IReporteQueries
{
    private readonly ApplicationDbContext _context;

    public ReporteQueries(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ReporteResumenDto> GetResumenAsync(ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        var resumenSolicitudes = await ApplySolicitudFilters(_context.SolicitudesHorasExtras.AsNoTracking(), filtro)
            .GroupBy(_ => 1)
            .Select(group => new SolicitudResumenProjection(
                group.Count(),
                group.Where(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Cumplida)
                    .Sum(solicitud => (int?)(solicitud.CantidadMinutosReal ?? solicitud.CantidadMinutos)) ?? 0,
                group.Where(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Cumplida && solicitud.TipoCompensacion == TipoCompensacionHoraExtra.Paga)
                    .Sum(solicitud => (int?)(solicitud.CantidadMinutosReal ?? solicitud.CantidadMinutos)) ?? 0,
                group.Count(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Cumplida && solicitud.TipoCompensacion == TipoCompensacionHoraExtra.Paga),
                group.Count(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Cumplida && solicitud.TipoCompensacion == TipoCompensacionHoraExtra.Paga &&
                    !solicitud.LiquidacionesHorasExtras.Any(liquidacion => liquidacion.Estado == EstadoLiquidacionHoraExtra.Procesada)),
                group.Count(solicitud => solicitud.LiquidacionesHorasExtras.Any(liquidacion => liquidacion.Estado == EstadoLiquidacionHoraExtra.Procesada)),
                group.Where(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Cumplida && solicitud.TipoCompensacion == TipoCompensacionHoraExtra.Compensatoria)
                    .Sum(solicitud => (int?)(solicitud.CantidadMinutosReal ?? solicitud.CantidadMinutos)) ?? 0,
                group.Count(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Cumplida && solicitud.TipoCompensacion == TipoCompensacionHoraExtra.Compensatoria),
                group.Count(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.PendienteAprobacionJefeSector),
                group.Count(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.PendienteAprobacionRrhh),
                group.Count(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Aprobada),
                group.Count(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Rechazada),
                group.Count(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Cancelada),
                group.Count(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Cumplida)))
            .FirstOrDefaultAsync(cancellationToken)
            ?? SolicitudResumenProjection.Empty;

        var movimientos = await GetMovimientosBancoAsync(filtro, cancellationToken);
        var liquidaciones = await ApplyLiquidacionFilters(_context.LiquidacionesHorasExtras.AsNoTracking(), filtro)
            .Select(liquidacion => new LiquidacionResumenProjection(liquidacion.Estado, liquidacion.CantidadMinutos))
            .ToListAsync(cancellationToken);

        var banco = new ReporteBancoResumenDto(
            movimientos.Sum(GetImpactoSaldo),
            movimientos.Where(movimiento => movimiento.TipoMovimiento == TipoMovimientoBancoHoras.Credito).Sum(movimiento => movimiento.CantidadMinutos),
            movimientos.Where(movimiento => movimiento.TipoMovimiento == TipoMovimientoBancoHoras.Debito).Sum(movimiento => movimiento.CantidadMinutos),
            movimientos.Where(movimiento => movimiento.TipoMovimiento == TipoMovimientoBancoHoras.AjustePositivo).Sum(movimiento => movimiento.CantidadMinutos),
            movimientos.Where(movimiento => movimiento.TipoMovimiento == TipoMovimientoBancoHoras.AjusteNegativo).Sum(movimiento => movimiento.CantidadMinutos));

        var resumenLiquidaciones = new ReporteLiquidacionesResumenDto(
            resumenSolicitudes.SolicitudesPendientesLiquidacion,
            liquidaciones.Count(liquidacion => liquidacion.Estado == EstadoLiquidacionHoraExtra.Procesada),
            liquidaciones.Count(liquidacion => liquidacion.Estado == EstadoLiquidacionHoraExtra.Anulada),
            liquidaciones.Where(liquidacion => liquidacion.Estado == EstadoLiquidacionHoraExtra.Procesada).Sum(liquidacion => liquidacion.CantidadMinutos));

        return new ReporteResumenDto(
            resumenSolicitudes.MinutosHorasExtras,
            resumenSolicitudes.CantidadSolicitudes,
            resumenSolicitudes.MinutosPagos,
            resumenSolicitudes.SolicitudesPagasCumplidas,
            resumenSolicitudes.SolicitudesPendientesLiquidacion,
            resumenSolicitudes.SolicitudesLiquidadas,
            resumenSolicitudes.MinutosCompensatorios,
            resumenSolicitudes.SolicitudesCompensatoriasCumplidas,
            resumenSolicitudes.PendientesJefe,
            resumenSolicitudes.PendientesRrhh,
            resumenSolicitudes.Aprobadas,
            resumenSolicitudes.Rechazadas,
            resumenSolicitudes.Canceladas,
            resumenSolicitudes.Cumplidas,
            banco,
            resumenLiquidaciones);
    }

    public async Task<List<ReporteHorasPeriodoDto>> GetHorasPorPeriodoAsync(ReporteFiltro filtro, AgrupacionReporte agrupacion, CancellationToken cancellationToken)
    {
        var horas = await ApplySolicitudFilters(_context.SolicitudesHorasExtras.AsNoTracking(), filtro)
            .Where(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Cumplida)
            .Select(solicitud => new HorasPeriodoProjection(
                solicitud.Fecha,
                solicitud.TipoCompensacion,
                solicitud.CantidadMinutosReal ?? solicitud.CantidadMinutos))
            .ToListAsync(cancellationToken);

        return horas
            .GroupBy(hora => GetInicioPeriodo(hora.Fecha, agrupacion))
            .OrderBy(group => group.Key)
            .Select(group => CreateHorasPeriodo(group.Key, agrupacion, group))
            .ToList();
    }

    public async Task<List<ReporteHorasSectorDto>> GetHorasPorSectorAsync(ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        var horas = await ApplySolicitudFilters(_context.SolicitudesHorasExtras.AsNoTracking(), filtro)
            .Where(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Cumplida)
            .Select(solicitud => new HorasSectorProjection(
                solicitud.SectorId,
                solicitud.Sector!.Nombre,
                solicitud.Id,
                solicitud.CantidadMinutosReal ?? solicitud.CantidadMinutos))
            .ToListAsync(cancellationToken);

        return horas
            .GroupBy(hora => new { hora.SectorId, hora.Sector })
            .Select(group => new ReporteHorasSectorDto(group.Key.SectorId, group.Key.Sector, group.Count(), group.Sum(item => item.Minutos)))
            .OrderByDescending(item => item.CantidadMinutos)
            .ThenBy(item => item.Sector)
            .ToList();
    }

    public async Task<List<ReporteHorasEmpleadoDto>> GetHorasPorEmpleadoAsync(ReporteFiltro filtro, int limite, CancellationToken cancellationToken)
    {
        var horas = await ApplySolicitudFilters(_context.SolicitudesHorasExtras.AsNoTracking(), filtro)
            .Where(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Cumplida)
            .Select(solicitud => new HorasEmpleadoProjection(
                solicitud.EmpleadoId,
                solicitud.Empleado!.Apellido + ", " + solicitud.Empleado.Nombre,
                solicitud.Empleado.Legajo,
                solicitud.SectorId,
                solicitud.Sector!.Nombre,
                solicitud.Id,
                solicitud.CantidadMinutosReal ?? solicitud.CantidadMinutos))
            .ToListAsync(cancellationToken);

        return horas
            .GroupBy(hora => new { hora.EmpleadoId, hora.Empleado, hora.Legajo, hora.SectorId, hora.Sector })
            .Select(group => new ReporteHorasEmpleadoDto(
                group.Key.EmpleadoId,
                group.Key.Empleado,
                group.Key.Legajo,
                group.Key.SectorId,
                group.Key.Sector,
                group.Count(),
                group.Sum(item => item.Minutos)))
            .OrderByDescending(item => item.CantidadMinutos)
            .ThenBy(item => item.Empleado)
            .Take(limite)
            .ToList();
    }

    public async Task<List<ReporteSolicitudesEstadoDto>> GetSolicitudesPorEstadoAsync(ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        var cantidades = await ApplySolicitudFilters(_context.SolicitudesHorasExtras.AsNoTracking(), filtro)
            .GroupBy(solicitud => solicitud.Estado)
            .Select(group => new { Estado = group.Key, Cantidad = group.Count() })
            .ToListAsync(cancellationToken);

        return Enum.GetValues<EstadoSolicitudHoraExtra>()
            .Select(estado => new ReporteSolicitudesEstadoDto(estado, cantidades.FirstOrDefault(item => item.Estado == estado)?.Cantidad ?? 0))
            .ToList();
    }

    public async Task<ReporteCompensacionDto> GetSolicitudesPorCompensacionAsync(ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        var valores = await ApplySolicitudFilters(_context.SolicitudesHorasExtras.AsNoTracking(), filtro)
            .Where(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Cumplida)
            .GroupBy(_ => 1)
            .Select(group => new CompensacionProjection(
                group.Count(solicitud => solicitud.TipoCompensacion == TipoCompensacionHoraExtra.Paga),
                group.Count(solicitud => solicitud.TipoCompensacion == TipoCompensacionHoraExtra.Compensatoria),
                group.Where(solicitud => solicitud.TipoCompensacion == TipoCompensacionHoraExtra.Paga)
                    .Sum(solicitud => (int?)(solicitud.CantidadMinutosReal ?? solicitud.CantidadMinutos)) ?? 0,
                group.Where(solicitud => solicitud.TipoCompensacion == TipoCompensacionHoraExtra.Compensatoria)
                    .Sum(solicitud => (int?)(solicitud.CantidadMinutosReal ?? solicitud.CantidadMinutos)) ?? 0))
            .FirstOrDefaultAsync(cancellationToken)
            ?? CompensacionProjection.Empty;

        return new ReporteCompensacionDto(valores.SolicitudesPagas, valores.SolicitudesCompensatorias, valores.MinutosPagos, valores.MinutosCompensatorios);
    }

    public async Task<List<ReporteBancoSectorDto>> GetBancoPorSectorAsync(ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        var movimientos = await GetMovimientosBancoAsync(filtro, cancellationToken);

        return movimientos
            .GroupBy(movimiento => new { movimiento.SectorId, movimiento.Sector })
            .Select(group => new ReporteBancoSectorDto(group.Key.SectorId, group.Key.Sector, group.Sum(GetImpactoSaldo)))
            .OrderByDescending(item => item.SaldoMinutos)
            .ThenBy(item => item.Sector)
            .ToList();
    }

    public async Task<List<ReporteBancoEmpleadoDto>> GetBancoPorEmpleadoAsync(ReporteFiltro filtro, int limite, CancellationToken cancellationToken)
    {
        var movimientos = await GetMovimientosBancoAsync(filtro, cancellationToken);
        var empleados = await GetEmpleadosBancoAsync(filtro, cancellationToken);
        var movimientosPorEmpleado = movimientos
            .GroupBy(movimiento => movimiento.EmpleadoId)
            .ToDictionary(group => group.Key, group => group);

        return empleados
            .Select(empleado =>
            {
                IEnumerable<BancoMovimientoProjection> movimientosEmpleado = movimientosPorEmpleado.TryGetValue(empleado.Id, out var grupo) ? grupo : [];
                return new ReporteBancoEmpleadoDto(
                    empleado.Id,
                    empleado.Empleado,
                    empleado.Legajo,
                    empleado.SectorId,
                    empleado.Sector,
                    movimientosEmpleado.Where(item => item.TipoMovimiento == TipoMovimientoBancoHoras.Credito).Sum(item => item.CantidadMinutos),
                    movimientosEmpleado.Where(item => item.TipoMovimiento == TipoMovimientoBancoHoras.Debito).Sum(item => item.CantidadMinutos),
                    movimientosEmpleado.Where(item => item.TipoMovimiento == TipoMovimientoBancoHoras.AjustePositivo).Sum(item => item.CantidadMinutos) -
                    movimientosEmpleado.Where(item => item.TipoMovimiento == TipoMovimientoBancoHoras.AjusteNegativo).Sum(item => item.CantidadMinutos),
                    movimientosEmpleado.Sum(GetImpactoSaldo),
                    movimientosEmpleado.Select(item => (DateTime?)item.FechaMovimiento).Max());
            })
            .OrderByDescending(item => item.SaldoMinutos)
            .ThenBy(item => item.Empleado)
            .Take(limite)
            .ToList();
    }

    public async Task<List<ReporteMovimientoPeriodoDto>> GetMovimientosBancoPorPeriodoAsync(ReporteFiltro filtro, AgrupacionReporte agrupacion, CancellationToken cancellationToken)
    {
        var movimientos = await GetMovimientosBancoAsync(filtro, cancellationToken);

        return movimientos
            .GroupBy(movimiento => GetInicioPeriodo(DateOnly.FromDateTime(movimiento.FechaMovimiento), agrupacion))
            .OrderBy(group => group.Key)
            .Select(group =>
            {
                var (fechaDesde, fechaHasta, periodo) = GetRangoPeriodo(group.Key, agrupacion);
                return new ReporteMovimientoPeriodoDto(
                    periodo,
                    fechaDesde,
                    fechaHasta,
                    group.Sum(item => Math.Max(GetImpactoSaldo(item), 0)),
                    group.Sum(item => Math.Abs(Math.Min(GetImpactoSaldo(item), 0))));
            })
            .ToList();
    }

    public async Task<List<ReporteLiquidacionPeriodoDto>> GetLiquidacionesPorPeriodoAsync(ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        var liquidaciones = await ApplyLiquidacionFilters(_context.LiquidacionesHorasExtras.AsNoTracking(), filtro)
            .Where(liquidacion => liquidacion.Estado == EstadoLiquidacionHoraExtra.Procesada)
            .Select(liquidacion => new { liquidacion.Periodo, liquidacion.CantidadMinutos })
            .ToListAsync(cancellationToken);

        return liquidaciones
            .GroupBy(liquidacion => liquidacion.Periodo)
            .Select(group => new ReporteLiquidacionPeriodoDto(group.Key, group.Count(), group.Sum(item => item.CantidadMinutos)))
            .OrderBy(item => item.Periodo)
            .ToList();
    }

    public async Task<ReporteDetallePaginadoDto> GetDetalleAsync(ReporteFiltro filtro, int pagina, int tamanoPagina, CampoOrdenReporteDetalle campoOrden, bool descendente, CancellationToken cancellationToken)
    {
        var query = ApplySolicitudFilters(_context.SolicitudesHorasExtras.AsNoTracking(), filtro);
        var total = await query.CountAsync(cancellationToken);
        query = ApplyDetalleOrden(query, campoOrden, descendente);

        var elementos = await ProjectDetalle(query)
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .ToListAsync(cancellationToken);

        return new ReporteDetallePaginadoDto(elementos, total, pagina, tamanoPagina);
    }

    public async Task<ReporteEmpleadoDto?> GetEmpleadoAsync(int empleadoId, ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        var empleado = await _context.Usuarios
            .AsNoTracking()
            .Where(usuario => usuario.Id == empleadoId && !usuario.EliminadoLogicamente && usuario.SectorId.HasValue)
            .Select(usuario => new EmpleadoProjection(usuario.Id, usuario.Apellido + ", " + usuario.Nombre, usuario.Legajo, usuario.SectorId!.Value, usuario.Sector!.Nombre))
            .FirstOrDefaultAsync(cancellationToken);

        if (empleado is null)
        {
            return null;
        }

        var filtroEmpleado = filtro with { EmpleadoId = empleadoId };
        var solicitudes = await ApplySolicitudFilters(_context.SolicitudesHorasExtras.AsNoTracking(), filtroEmpleado)
            .Select(solicitud => new SolicitudEmpleadoProjection(
                solicitud.Estado,
                solicitud.TipoCompensacion,
                solicitud.CantidadMinutosReal ?? solicitud.CantidadMinutos))
            .ToListAsync(cancellationToken);
        var movimientos = await GetMovimientosBancoAsync(filtroEmpleado, cancellationToken);
        var minutosLiquidados = await ApplyLiquidacionFilters(_context.LiquidacionesHorasExtras.AsNoTracking(), filtroEmpleado)
            .Where(liquidacion => liquidacion.Estado == EstadoLiquidacionHoraExtra.Procesada)
            .SumAsync(liquidacion => (int?)liquidacion.CantidadMinutos, cancellationToken) ?? 0;

        return new ReporteEmpleadoDto(
            empleado.Id,
            empleado.Empleado,
            empleado.Legajo,
            empleado.SectorId,
            empleado.Sector,
            solicitudes.Count,
            solicitudes.Where(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Cumplida).Sum(solicitud => solicitud.Minutos),
            solicitudes.Where(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Cumplida && solicitud.TipoCompensacion == TipoCompensacionHoraExtra.Paga).Sum(solicitud => solicitud.Minutos),
            solicitudes.Where(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Cumplida && solicitud.TipoCompensacion == TipoCompensacionHoraExtra.Compensatoria).Sum(solicitud => solicitud.Minutos),
            solicitudes.Count(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Rechazada),
            solicitudes.Count(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Cancelada),
            solicitudes.Count(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Cumplida),
            movimientos.Sum(GetImpactoSaldo),
            movimientos.Where(movimiento => movimiento.TipoMovimiento == TipoMovimientoBancoHoras.Credito).Sum(movimiento => movimiento.CantidadMinutos),
            movimientos.Where(movimiento => movimiento.TipoMovimiento == TipoMovimientoBancoHoras.Debito).Sum(movimiento => movimiento.CantidadMinutos),
            minutosLiquidados);
    }

    public async Task<ReporteSectorDto?> GetSectorAsync(int sectorId, ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        var sector = await _context.Sectores
            .AsNoTracking()
            .Where(item => item.Id == sectorId && !item.EliminadoLogicamente)
            .Select(item => new { item.Id, item.Nombre })
            .FirstOrDefaultAsync(cancellationToken);

        if (sector is null)
        {
            return null;
        }

        var filtroSector = filtro with { SectorId = sectorId };
        var solicitudes = await ApplySolicitudFilters(_context.SolicitudesHorasExtras.AsNoTracking(), filtroSector)
            .Select(solicitud => new SolicitudEmpleadoProjection(
                solicitud.Estado,
                solicitud.TipoCompensacion,
                solicitud.CantidadMinutosReal ?? solicitud.CantidadMinutos))
            .ToListAsync(cancellationToken);
        var movimientos = await GetMovimientosBancoAsync(filtroSector, cancellationToken);
        var minutosLiquidados = await ApplyLiquidacionFilters(_context.LiquidacionesHorasExtras.AsNoTracking(), filtroSector)
            .Where(liquidacion => liquidacion.Estado == EstadoLiquidacionHoraExtra.Procesada)
            .SumAsync(liquidacion => (int?)liquidacion.CantidadMinutos, cancellationToken) ?? 0;
        var cantidadEmpleados = await _context.Usuarios
            .AsNoTracking()
            .CountAsync(usuario => usuario.SectorId == sectorId && !usuario.EliminadoLogicamente, cancellationToken);

        return new ReporteSectorDto(
            sector.Id,
            sector.Nombre,
            cantidadEmpleados,
            solicitudes.Count,
            solicitudes.Where(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Cumplida).Sum(solicitud => solicitud.Minutos),
            solicitudes.Where(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Cumplida && solicitud.TipoCompensacion == TipoCompensacionHoraExtra.Paga).Sum(solicitud => solicitud.Minutos),
            solicitudes.Where(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Cumplida && solicitud.TipoCompensacion == TipoCompensacionHoraExtra.Compensatoria).Sum(solicitud => solicitud.Minutos),
            minutosLiquidados,
            movimientos.Sum(GetImpactoSaldo),
            solicitudes.Count(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Aprobada),
            solicitudes.Count(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Rechazada));
    }

    public Task<List<ReporteLiquidacionDetalleDto>> GetLiquidacionesAsync(ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        return ApplyLiquidacionFilters(_context.LiquidacionesHorasExtras.AsNoTracking(), filtro)
            .OrderByDescending(liquidacion => liquidacion.Periodo)
            .ThenBy(liquidacion => liquidacion.Empleado!.Apellido)
            .ThenBy(liquidacion => liquidacion.Empleado!.Nombre)
            .Select(liquidacion => new ReporteLiquidacionDetalleDto(
                liquidacion.Id,
                liquidacion.Periodo,
                liquidacion.SolicitudHoraExtraId,
                liquidacion.EmpleadoId,
                liquidacion.Empleado!.Apellido + ", " + liquidacion.Empleado.Nombre,
                liquidacion.Empleado.Legajo,
                liquidacion.SolicitudHoraExtra!.SectorId,
                liquidacion.SolicitudHoraExtra.Sector!.Nombre,
                liquidacion.CantidadMinutos,
                liquidacion.Estado,
                liquidacion.FechaProcesamiento,
                liquidacion.ProcesadoPorUsuario == null ? null : liquidacion.ProcesadoPorUsuario.Apellido + ", " + liquidacion.ProcesadoPorUsuario.Nombre))
            .ToListAsync(cancellationToken);
    }

    public Task<List<ReporteSolicitudDetalleDto>> GetDetalleParaExportarAsync(ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        return ProjectDetalle(ApplyDetalleOrden(ApplySolicitudFilters(_context.SolicitudesHorasExtras.AsNoTracking(), filtro), CampoOrdenReporteDetalle.Fecha, true))
            .ToListAsync(cancellationToken);
    }

    private IQueryable<SolicitudHoraExtra> ApplySolicitudFilters(IQueryable<SolicitudHoraExtra> query, ReporteFiltro filtro)
    {
        if (filtro.FechaDesde.HasValue)
        {
            query = query.Where(solicitud => solicitud.Fecha >= filtro.FechaDesde.Value);
        }

        if (filtro.FechaHasta.HasValue)
        {
            query = query.Where(solicitud => solicitud.Fecha <= filtro.FechaHasta.Value);
        }

        if (filtro.Anio.HasValue)
        {
            query = query.Where(solicitud => solicitud.Fecha.Year == filtro.Anio.Value);
        }

        if (filtro.Mes.HasValue)
        {
            query = query.Where(solicitud => solicitud.Fecha.Month == filtro.Mes.Value);
        }

        if (filtro.EmpleadoId.HasValue)
        {
            query = query.Where(solicitud => solicitud.EmpleadoId == filtro.EmpleadoId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Legajo))
        {
            var legajo = filtro.Legajo.Trim();
            query = query.Where(solicitud => solicitud.Empleado!.Legajo.Contains(legajo));
        }

        if (filtro.SectorId.HasValue)
        {
            query = query.Where(solicitud => solicitud.SectorId == filtro.SectorId.Value);
        }

        if (filtro.TipoCompensacion.HasValue)
        {
            query = query.Where(solicitud => solicitud.TipoCompensacion == filtro.TipoCompensacion.Value);
        }

        if (filtro.EstadoSolicitud.HasValue)
        {
            query = query.Where(solicitud => solicitud.Estado == filtro.EstadoSolicitud.Value);
        }

        if (filtro.EstadoAprobacionJefeSector.HasValue)
        {
            query = query.Where(solicitud => solicitud.EstadoAprobacionJefeSector == filtro.EstadoAprobacionJefeSector.Value);
        }

        if (filtro.EstadoAprobacionRrhh.HasValue)
        {
            query = query.Where(solicitud => solicitud.EstadoAprobacionRrhh == filtro.EstadoAprobacionRrhh.Value);
        }

        if (filtro.Cumplidas.HasValue)
        {
            query = query.Where(solicitud => (solicitud.Estado == EstadoSolicitudHoraExtra.Cumplida) == filtro.Cumplidas.Value);
        }

        if (filtro.Liquidadas.HasValue)
        {
            query = query.Where(solicitud => solicitud.LiquidacionesHorasExtras.Any(liquidacion => liquidacion.Estado == EstadoLiquidacionHoraExtra.Procesada) == filtro.Liquidadas.Value);
        }

        if (filtro.TipoMovimientoBancoHoras.HasValue)
        {
            query = query.Where(solicitud => _context.MovimientosBancoHoras.Any(movimiento =>
                movimiento.SolicitudHoraExtraId == solicitud.Id &&
                !movimiento.Anulado &&
                movimiento.TipoMovimiento == filtro.TipoMovimientoBancoHoras.Value));
        }

        return query;
    }

    private IQueryable<LiquidacionHoraExtra> ApplyLiquidacionFilters(IQueryable<LiquidacionHoraExtra> query, ReporteFiltro filtro)
    {
        query = query.Where(liquidacion => liquidacion.SolicitudHoraExtra != null);

        if (filtro.FechaDesde.HasValue)
        {
            query = query.Where(liquidacion => liquidacion.SolicitudHoraExtra!.Fecha >= filtro.FechaDesde.Value);
        }

        if (filtro.FechaHasta.HasValue)
        {
            query = query.Where(liquidacion => liquidacion.SolicitudHoraExtra!.Fecha <= filtro.FechaHasta.Value);
        }

        if (filtro.Anio.HasValue)
        {
            query = query.Where(liquidacion => liquidacion.SolicitudHoraExtra!.Fecha.Year == filtro.Anio.Value);
        }

        if (filtro.Mes.HasValue)
        {
            query = query.Where(liquidacion => liquidacion.SolicitudHoraExtra!.Fecha.Month == filtro.Mes.Value);
        }

        if (filtro.EmpleadoId.HasValue)
        {
            query = query.Where(liquidacion => liquidacion.EmpleadoId == filtro.EmpleadoId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Legajo))
        {
            var legajo = filtro.Legajo.Trim();
            query = query.Where(liquidacion => liquidacion.Empleado!.Legajo.Contains(legajo));
        }

        if (filtro.SectorId.HasValue)
        {
            query = query.Where(liquidacion => liquidacion.SolicitudHoraExtra!.SectorId == filtro.SectorId.Value);
        }

        if (filtro.TipoCompensacion.HasValue)
        {
            query = query.Where(liquidacion => liquidacion.SolicitudHoraExtra!.TipoCompensacion == filtro.TipoCompensacion.Value);
        }

        if (filtro.EstadoSolicitud.HasValue)
        {
            query = query.Where(liquidacion => liquidacion.SolicitudHoraExtra!.Estado == filtro.EstadoSolicitud.Value);
        }

        if (filtro.EstadoAprobacionJefeSector.HasValue)
        {
            query = query.Where(liquidacion => liquidacion.SolicitudHoraExtra!.EstadoAprobacionJefeSector == filtro.EstadoAprobacionJefeSector.Value);
        }

        if (filtro.EstadoAprobacionRrhh.HasValue)
        {
            query = query.Where(liquidacion => liquidacion.SolicitudHoraExtra!.EstadoAprobacionRrhh == filtro.EstadoAprobacionRrhh.Value);
        }

        if (filtro.Cumplidas.HasValue)
        {
            query = query.Where(liquidacion => (liquidacion.SolicitudHoraExtra!.Estado == EstadoSolicitudHoraExtra.Cumplida) == filtro.Cumplidas.Value);
        }

        if (filtro.Liquidadas.HasValue)
        {
            query = query.Where(liquidacion => (liquidacion.Estado == EstadoLiquidacionHoraExtra.Procesada) == filtro.Liquidadas.Value);
        }

        if (filtro.TipoMovimientoBancoHoras.HasValue)
        {
            query = query.Where(liquidacion => _context.MovimientosBancoHoras.Any(movimiento =>
                movimiento.SolicitudHoraExtraId == liquidacion.SolicitudHoraExtraId &&
                !movimiento.Anulado &&
                movimiento.TipoMovimiento == filtro.TipoMovimientoBancoHoras.Value));
        }

        return query;
    }

    private async Task<List<BancoMovimientoProjection>> GetMovimientosBancoAsync(ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        var query = _context.MovimientosBancoHoras
            .AsNoTracking()
            .Where(movimiento => !movimiento.Anulado && movimiento.Empleado != null && movimiento.Empleado.SectorId.HasValue);

        if (filtro.FechaDesde.HasValue)
        {
            var desde = filtro.FechaDesde.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(movimiento => movimiento.FechaMovimiento >= desde);
        }

        if (filtro.FechaHasta.HasValue)
        {
            var hastaExclusiva = filtro.FechaHasta.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(movimiento => movimiento.FechaMovimiento < hastaExclusiva);
        }

        if (filtro.Anio.HasValue)
        {
            query = query.Where(movimiento => movimiento.FechaMovimiento.Year == filtro.Anio.Value);
        }

        if (filtro.Mes.HasValue)
        {
            query = query.Where(movimiento => movimiento.FechaMovimiento.Month == filtro.Mes.Value);
        }

        if (filtro.EmpleadoId.HasValue)
        {
            query = query.Where(movimiento => movimiento.EmpleadoId == filtro.EmpleadoId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Legajo))
        {
            var legajo = filtro.Legajo.Trim();
            query = query.Where(movimiento => movimiento.Empleado!.Legajo.Contains(legajo));
        }

        if (filtro.SectorId.HasValue)
        {
            query = query.Where(movimiento => movimiento.Empleado!.SectorId == filtro.SectorId.Value);
        }

        if (filtro.TipoMovimientoBancoHoras.HasValue)
        {
            query = query.Where(movimiento => movimiento.TipoMovimiento == filtro.TipoMovimientoBancoHoras.Value);
        }

        var requiresSolicitudFilter = filtro.TipoCompensacion.HasValue || filtro.EstadoSolicitud.HasValue ||
            filtro.EstadoAprobacionJefeSector.HasValue || filtro.EstadoAprobacionRrhh.HasValue ||
            filtro.Cumplidas.HasValue || filtro.Liquidadas.HasValue;

        if (requiresSolicitudFilter)
        {
            query = query.Where(movimiento => movimiento.SolicitudHoraExtra != null);

            if (filtro.TipoCompensacion.HasValue)
            {
                query = query.Where(movimiento => movimiento.SolicitudHoraExtra!.TipoCompensacion == filtro.TipoCompensacion.Value);
            }

            if (filtro.EstadoSolicitud.HasValue)
            {
                query = query.Where(movimiento => movimiento.SolicitudHoraExtra!.Estado == filtro.EstadoSolicitud.Value);
            }

            if (filtro.EstadoAprobacionJefeSector.HasValue)
            {
                query = query.Where(movimiento => movimiento.SolicitudHoraExtra!.EstadoAprobacionJefeSector == filtro.EstadoAprobacionJefeSector.Value);
            }

            if (filtro.EstadoAprobacionRrhh.HasValue)
            {
                query = query.Where(movimiento => movimiento.SolicitudHoraExtra!.EstadoAprobacionRrhh == filtro.EstadoAprobacionRrhh.Value);
            }

            if (filtro.Cumplidas.HasValue)
            {
                query = query.Where(movimiento => (movimiento.SolicitudHoraExtra!.Estado == EstadoSolicitudHoraExtra.Cumplida) == filtro.Cumplidas.Value);
            }

            if (filtro.Liquidadas.HasValue)
            {
                query = query.Where(movimiento => movimiento.SolicitudHoraExtra!.LiquidacionesHorasExtras
                    .Any(liquidacion => liquidacion.Estado == EstadoLiquidacionHoraExtra.Procesada) == filtro.Liquidadas.Value);
            }
        }

        return await query
            .Select(movimiento => new BancoMovimientoProjection(
                movimiento.EmpleadoId,
                movimiento.Empleado!.Apellido + ", " + movimiento.Empleado.Nombre,
                movimiento.Empleado.Legajo,
                movimiento.Empleado.SectorId!.Value,
                movimiento.Empleado.Sector!.Nombre,
                movimiento.TipoMovimiento,
                movimiento.CantidadMinutos,
                movimiento.MovimientoRelacionado == null ? null : movimiento.MovimientoRelacionado.TipoMovimiento,
                movimiento.FechaMovimiento))
            .ToListAsync(cancellationToken);
    }

    private Task<List<EmpleadoProjection>> GetEmpleadosBancoAsync(ReporteFiltro filtro, CancellationToken cancellationToken)
    {
        var query = _context.Usuarios
            .AsNoTracking()
            .Where(usuario => !usuario.EliminadoLogicamente && usuario.SectorId.HasValue);

        if (filtro.EmpleadoId.HasValue)
        {
            query = query.Where(usuario => usuario.Id == filtro.EmpleadoId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Legajo))
        {
            var legajo = filtro.Legajo.Trim();
            query = query.Where(usuario => usuario.Legajo.Contains(legajo));
        }

        if (filtro.SectorId.HasValue)
        {
            query = query.Where(usuario => usuario.SectorId == filtro.SectorId.Value);
        }

        return query
            .Select(usuario => new EmpleadoProjection(
                usuario.Id,
                usuario.Apellido + ", " + usuario.Nombre,
                usuario.Legajo,
                usuario.SectorId!.Value,
                usuario.Sector!.Nombre))
            .ToListAsync(cancellationToken);
    }

    private static IQueryable<SolicitudHoraExtra> ApplyDetalleOrden(IQueryable<SolicitudHoraExtra> query, CampoOrdenReporteDetalle campoOrden, bool descendente)
    {
        return (campoOrden, descendente) switch
        {
            (CampoOrdenReporteDetalle.Empleado, false) => query.OrderBy(solicitud => solicitud.Empleado!.Apellido).ThenBy(solicitud => solicitud.Empleado!.Nombre).ThenBy(solicitud => solicitud.Id),
            (CampoOrdenReporteDetalle.Empleado, true) => query.OrderByDescending(solicitud => solicitud.Empleado!.Apellido).ThenByDescending(solicitud => solicitud.Empleado!.Nombre).ThenByDescending(solicitud => solicitud.Id),
            (CampoOrdenReporteDetalle.Sector, false) => query.OrderBy(solicitud => solicitud.Sector!.Nombre).ThenBy(solicitud => solicitud.Empleado!.Apellido).ThenBy(solicitud => solicitud.Id),
            (CampoOrdenReporteDetalle.Sector, true) => query.OrderByDescending(solicitud => solicitud.Sector!.Nombre).ThenByDescending(solicitud => solicitud.Empleado!.Apellido).ThenByDescending(solicitud => solicitud.Id),
            (CampoOrdenReporteDetalle.Duracion, false) => query.OrderBy(solicitud => solicitud.CantidadMinutosReal ?? solicitud.CantidadMinutos).ThenBy(solicitud => solicitud.Id),
            (CampoOrdenReporteDetalle.Duracion, true) => query.OrderByDescending(solicitud => solicitud.CantidadMinutosReal ?? solicitud.CantidadMinutos).ThenByDescending(solicitud => solicitud.Id),
            (CampoOrdenReporteDetalle.Estado, false) => query.OrderBy(solicitud => solicitud.Estado).ThenBy(solicitud => solicitud.Fecha).ThenBy(solicitud => solicitud.Id),
            (CampoOrdenReporteDetalle.Estado, true) => query.OrderByDescending(solicitud => solicitud.Estado).ThenByDescending(solicitud => solicitud.Fecha).ThenByDescending(solicitud => solicitud.Id),
            (_, false) => query.OrderBy(solicitud => solicitud.Fecha).ThenBy(solicitud => solicitud.Id),
            _ => query.OrderByDescending(solicitud => solicitud.Fecha).ThenByDescending(solicitud => solicitud.Id)
        };
    }

    private static IQueryable<ReporteSolicitudDetalleDto> ProjectDetalle(IQueryable<SolicitudHoraExtra> query)
    {
        return query.Select(solicitud => new ReporteSolicitudDetalleDto(
            solicitud.Id,
            solicitud.EmpleadoId,
            solicitud.Empleado!.Apellido + ", " + solicitud.Empleado.Nombre,
            solicitud.Empleado.Legajo,
            solicitud.SectorId,
            solicitud.Sector!.Nombre,
            solicitud.Fecha,
            solicitud.HoraEntrada,
            solicitud.HoraSalida,
            solicitud.CantidadMinutos,
            solicitud.CantidadMinutosReal,
            solicitud.TipoCompensacion,
            solicitud.Estado,
            solicitud.EstadoAprobacionJefeSector,
            solicitud.EstadoAprobacionRrhh,
            solicitud.Estado == EstadoSolicitudHoraExtra.Cumplida,
            solicitud.LiquidacionesHorasExtras.Any(liquidacion => liquidacion.Estado == EstadoLiquidacionHoraExtra.Procesada),
            solicitud.JefeSectorAprobador == null ? null : solicitud.JefeSectorAprobador.Apellido + ", " + solicitud.JefeSectorAprobador.Nombre,
            solicitud.UsuarioRrhhAprobador == null ? null : solicitud.UsuarioRrhhAprobador.Apellido + ", " + solicitud.UsuarioRrhhAprobador.Nombre));
    }

    private static int GetImpactoSaldo(BancoMovimientoProjection movimiento)
    {
        return movimiento.TipoMovimiento switch
        {
            TipoMovimientoBancoHoras.Credito or TipoMovimientoBancoHoras.AjustePositivo => movimiento.CantidadMinutos,
            TipoMovimientoBancoHoras.Debito or TipoMovimientoBancoHoras.AjusteNegativo => -movimiento.CantidadMinutos,
            TipoMovimientoBancoHoras.Reversion when movimiento.TipoMovimientoRelacionado is TipoMovimientoBancoHoras.Credito or TipoMovimientoBancoHoras.AjustePositivo => -movimiento.CantidadMinutos,
            TipoMovimientoBancoHoras.Reversion when movimiento.TipoMovimientoRelacionado is TipoMovimientoBancoHoras.Debito or TipoMovimientoBancoHoras.AjusteNegativo => movimiento.CantidadMinutos,
            _ => 0
        };
    }

    private static DateOnly GetInicioPeriodo(DateOnly fecha, AgrupacionReporte agrupacion)
    {
        return agrupacion switch
        {
            AgrupacionReporte.Dia => fecha,
            AgrupacionReporte.Semana => fecha.AddDays(-(((int)fecha.DayOfWeek + 6) % 7)),
            _ => new DateOnly(fecha.Year, fecha.Month, 1)
        };
    }

    private static ReporteHorasPeriodoDto CreateHorasPeriodo(DateOnly inicio, AgrupacionReporte agrupacion, IGrouping<DateOnly, HorasPeriodoProjection> group)
    {
        var (fechaDesde, fechaHasta, periodo) = GetRangoPeriodo(inicio, agrupacion);
        return new ReporteHorasPeriodoDto(
            periodo,
            fechaDesde,
            fechaHasta,
            group.Where(item => item.TipoCompensacion == TipoCompensacionHoraExtra.Paga).Sum(item => item.Minutos),
            group.Where(item => item.TipoCompensacion == TipoCompensacionHoraExtra.Compensatoria).Sum(item => item.Minutos));
    }

    private static (DateOnly FechaDesde, DateOnly FechaHasta, string Periodo) GetRangoPeriodo(DateOnly inicio, AgrupacionReporte agrupacion)
    {
        return agrupacion switch
        {
            AgrupacionReporte.Dia => (inicio, inicio, inicio.ToString("yyyy-MM-dd")),
            AgrupacionReporte.Semana => (inicio, inicio.AddDays(6), $"{inicio:yyyy-MM-dd} al {inicio.AddDays(6):yyyy-MM-dd}"),
            _ => (inicio, inicio.AddMonths(1).AddDays(-1), inicio.ToString("yyyy-MM"))
        };
    }

    private sealed record SolicitudResumenProjection(
        int CantidadSolicitudes,
        int MinutosHorasExtras,
        int MinutosPagos,
        int SolicitudesPagasCumplidas,
        int SolicitudesPendientesLiquidacion,
        int SolicitudesLiquidadas,
        int MinutosCompensatorios,
        int SolicitudesCompensatoriasCumplidas,
        int PendientesJefe,
        int PendientesRrhh,
        int Aprobadas,
        int Rechazadas,
        int Canceladas,
        int Cumplidas)
    {
        public static SolicitudResumenProjection Empty { get; } = new(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
    }

    private sealed record LiquidacionResumenProjection(EstadoLiquidacionHoraExtra Estado, int CantidadMinutos);
    private sealed record HorasPeriodoProjection(DateOnly Fecha, TipoCompensacionHoraExtra TipoCompensacion, int Minutos);
    private sealed record HorasSectorProjection(int SectorId, string Sector, int SolicitudId, int Minutos);
    private sealed record HorasEmpleadoProjection(int EmpleadoId, string Empleado, string Legajo, int SectorId, string Sector, int SolicitudId, int Minutos);
    private sealed record CompensacionProjection(int SolicitudesPagas, int SolicitudesCompensatorias, int MinutosPagos, int MinutosCompensatorios)
    {
        public static CompensacionProjection Empty { get; } = new(0, 0, 0, 0);
    }

    private sealed record BancoMovimientoProjection(
        int EmpleadoId,
        string Empleado,
        string Legajo,
        int SectorId,
        string Sector,
        TipoMovimientoBancoHoras TipoMovimiento,
        int CantidadMinutos,
        TipoMovimientoBancoHoras? TipoMovimientoRelacionado,
        DateTime FechaMovimiento);

    private sealed record EmpleadoProjection(int Id, string Empleado, string Legajo, int SectorId, string Sector);
    private sealed record SolicitudEmpleadoProjection(EstadoSolicitudHoraExtra Estado, TipoCompensacionHoraExtra TipoCompensacion, int Minutos);
}
