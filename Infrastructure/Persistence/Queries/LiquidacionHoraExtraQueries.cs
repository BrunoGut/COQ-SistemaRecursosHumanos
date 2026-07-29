using Application.Common.Contracts;
using Application.LiquidacionesHorasExtras;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Queries;

internal sealed class LiquidacionHoraExtraQueries : ILiquidacionHoraExtraQueries
{
    private readonly ApplicationDbContext _context;

    public LiquidacionHoraExtraQueries(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<LiquidacionHoraExtra?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return _context.LiquidacionesHorasExtras
            .AsNoTracking()
            .FirstOrDefaultAsync(liquidacion => liquidacion.Id == id, cancellationToken);
    }

    public Task<LiquidacionHoraExtra?> GetActiveBySolicitudHoraExtraAsync(int solicitudHoraExtraId, CancellationToken cancellationToken)
    {
        return _context.LiquidacionesHorasExtras
            .AsNoTracking()
            .FirstOrDefaultAsync(liquidacion =>
                liquidacion.SolicitudHoraExtraId == solicitudHoraExtraId &&
                liquidacion.Estado != EstadoLiquidacionHoraExtra.Anulada,
                cancellationToken);
    }

    public Task<LiquidacionHoraExtraDetailsDto?> GetDetailsAsync(int id, CancellationToken cancellationToken)
    {
        return ProjectDetails(_context.LiquidacionesHorasExtras.AsNoTracking().Where(liquidacion => liquidacion.Id == id))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<List<SolicitudPendienteLiquidacionHoraExtraDto>> ListSolicitudesPendientesAsync(SolicitudPendienteLiquidacionHoraExtraFilter filter, CancellationToken cancellationToken)
    {
        var query = _context.SolicitudesHorasExtras
            .AsNoTracking()
            .Where(solicitud => solicitud.TipoCompensacion == TipoCompensacionHoraExtra.Paga)
            .Where(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Cumplida)
            .Where(solicitud => !solicitud.LiquidacionesHorasExtras.Any(liquidacion => liquidacion.Estado != EstadoLiquidacionHoraExtra.Anulada));

        if (filter.EmpleadoId.HasValue)
        {
            query = query.Where(solicitud => solicitud.EmpleadoId == filter.EmpleadoId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Legajo))
        {
            var legajo = filter.Legajo.Trim();
            query = query.Where(solicitud => solicitud.Empleado!.Legajo.Contains(legajo));
        }

        if (filter.SectorId.HasValue)
        {
            query = query.Where(solicitud => solicitud.SectorId == filter.SectorId.Value);
        }

        if (filter.FechaCumplimientoDesde.HasValue)
        {
            var from = filter.FechaCumplimientoDesde.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(solicitud => solicitud.FechaCumplimiento.HasValue && solicitud.FechaCumplimiento.Value >= from);
        }

        if (filter.FechaCumplimientoHasta.HasValue)
        {
            var to = filter.FechaCumplimientoHasta.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(solicitud => solicitud.FechaCumplimiento.HasValue && solicitud.FechaCumplimiento.Value < to);
        }

        if (filter.JefeResponsableId.HasValue)
        {
            query = query.Where(solicitud => solicitud.JefeSectorAprobadorId == filter.JefeResponsableId.Value);
        }

        if (TryGetPeriodoRange(filter.Periodo, out var periodoDesde, out var periodoHasta))
        {
            query = query.Where(solicitud => solicitud.FechaCumplimiento.HasValue &&
                solicitud.FechaCumplimiento.Value >= periodoDesde &&
                solicitud.FechaCumplimiento.Value < periodoHasta);
        }

        return query
            .OrderBy(solicitud => solicitud.Empleado!.Apellido)
            .ThenBy(solicitud => solicitud.Empleado!.Nombre)
            .ThenBy(solicitud => solicitud.Fecha)
            .Select(solicitud => new SolicitudPendienteLiquidacionHoraExtraDto(
                solicitud.Id,
                solicitud.EmpleadoId,
                solicitud.Empleado!.Apellido + ", " + solicitud.Empleado.Nombre,
                solicitud.Empleado.Legajo,
                solicitud.SectorId,
                solicitud.Sector!.Nombre,
                solicitud.Fecha,
                solicitud.FechaCumplimiento,
                solicitud.CantidadMinutos,
                solicitud.CantidadMinutosReal,
                solicitud.CantidadMinutosReal ?? solicitud.CantidadMinutos,
                solicitud.JefeSectorAprobadorId,
                solicitud.JefeSectorAprobador == null ? null : solicitud.JefeSectorAprobador.Apellido + ", " + solicitud.JefeSectorAprobador.Nombre))
            .ToListAsync(cancellationToken);
    }

    public Task<List<LiquidacionHoraExtraListItemDto>> ListAsync(LiquidacionHoraExtraFilter filter, CancellationToken cancellationToken)
    {
        var query = ApplyLiquidacionFilters(_context.LiquidacionesHorasExtras.AsNoTracking(), filter);
        return ProjectList(query).ToListAsync(cancellationToken);
    }

    public Task<List<LiquidacionHoraExtraListItemDto>> ListMineAsync(int empleadoId, LiquidacionHoraExtraEmpleadoFilter filter, CancellationToken cancellationToken)
    {
        var query = _context.LiquidacionesHorasExtras
            .AsNoTracking()
            .Where(liquidacion => liquidacion.EmpleadoId == empleadoId);

        if (!string.IsNullOrWhiteSpace(filter.Periodo))
        {
            var periodo = filter.Periodo.Trim();
            query = query.Where(liquidacion => liquidacion.Periodo == periodo);
        }

        if (filter.Estado.HasValue)
        {
            query = query.Where(liquidacion => liquidacion.Estado == filter.Estado.Value);
        }

        return ProjectList(query).ToListAsync(cancellationToken);
    }

    public Task<List<LiquidacionHoraExtraListItemDto>> ExportAsync(LiquidacionHoraExtraExportFilter filter, CancellationToken cancellationToken)
    {
        var periodo = filter.Periodo.Trim();
        var query = _context.LiquidacionesHorasExtras
            .AsNoTracking()
            .Where(liquidacion => liquidacion.Periodo == periodo);

        if (filter.Estado.HasValue)
        {
            query = query.Where(liquidacion => liquidacion.Estado == filter.Estado.Value);
        }

        return ProjectList(query).ToListAsync(cancellationToken);
    }

    private static IQueryable<LiquidacionHoraExtra> ApplyLiquidacionFilters(IQueryable<LiquidacionHoraExtra> query, LiquidacionHoraExtraFilter filter)
    {
        if (filter.EmpleadoId.HasValue)
        {
            query = query.Where(liquidacion => liquidacion.EmpleadoId == filter.EmpleadoId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Legajo))
        {
            var legajo = filter.Legajo.Trim();
            query = query.Where(liquidacion => liquidacion.Empleado!.Legajo.Contains(legajo));
        }

        if (filter.SectorId.HasValue)
        {
            query = query.Where(liquidacion => liquidacion.SolicitudHoraExtra!.SectorId == filter.SectorId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Periodo))
        {
            var periodo = filter.Periodo.Trim();
            query = query.Where(liquidacion => liquidacion.Periodo == periodo);
        }

        if (filter.Estado.HasValue)
        {
            query = query.Where(liquidacion => liquidacion.Estado == filter.Estado.Value);
        }

        if (filter.FechaProcesamientoDesde.HasValue)
        {
            var from = filter.FechaProcesamientoDesde.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(liquidacion => liquidacion.FechaProcesamiento.HasValue && liquidacion.FechaProcesamiento.Value >= from);
        }

        if (filter.FechaProcesamientoHasta.HasValue)
        {
            var to = filter.FechaProcesamientoHasta.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(liquidacion => liquidacion.FechaProcesamiento.HasValue && liquidacion.FechaProcesamiento.Value < to);
        }

        if (filter.ProcesadoPorUsuarioId.HasValue)
        {
            query = query.Where(liquidacion => liquidacion.ProcesadoPorUsuarioId == filter.ProcesadoPorUsuarioId.Value);
        }

        return query;
    }

    private static IQueryable<LiquidacionHoraExtraListItemDto> ProjectList(IQueryable<LiquidacionHoraExtra> query)
    {
        return query
            .OrderByDescending(liquidacion => liquidacion.Periodo)
            .ThenBy(liquidacion => liquidacion.Empleado!.Apellido)
            .ThenBy(liquidacion => liquidacion.Empleado!.Nombre)
            .Select(liquidacion => new LiquidacionHoraExtraListItemDto(
                liquidacion.Id,
                liquidacion.SolicitudHoraExtraId,
                liquidacion.EmpleadoId,
                liquidacion.Empleado!.Apellido + ", " + liquidacion.Empleado.Nombre,
                liquidacion.Empleado.Legajo,
                liquidacion.SolicitudHoraExtra!.SectorId,
                liquidacion.SolicitudHoraExtra.Sector!.Nombre,
                liquidacion.Periodo,
                liquidacion.CantidadMinutos,
                liquidacion.Estado,
                liquidacion.FechaProcesamiento,
                liquidacion.ProcesadoPorUsuarioId,
                liquidacion.ProcesadoPorUsuario == null ? null : liquidacion.ProcesadoPorUsuario.Apellido + ", " + liquidacion.ProcesadoPorUsuario.Nombre));
    }

    private static IQueryable<LiquidacionHoraExtraDetailsDto> ProjectDetails(IQueryable<LiquidacionHoraExtra> query)
    {
        return query
            .Select(liquidacion => new LiquidacionHoraExtraDetailsDto(
                liquidacion.Id,
                liquidacion.SolicitudHoraExtraId,
                liquidacion.EmpleadoId,
                liquidacion.Empleado!.Apellido + ", " + liquidacion.Empleado.Nombre,
                liquidacion.Empleado.Legajo,
                liquidacion.SolicitudHoraExtra!.SectorId,
                liquidacion.SolicitudHoraExtra.Sector!.Nombre,
                liquidacion.Periodo,
                liquidacion.CantidadMinutos,
                liquidacion.Estado,
                liquidacion.FechaProcesamiento,
                liquidacion.ProcesadoPorUsuarioId,
                liquidacion.ProcesadoPorUsuario == null ? null : liquidacion.ProcesadoPorUsuario.Apellido + ", " + liquidacion.ProcesadoPorUsuario.Nombre,
                liquidacion.Observaciones,
                liquidacion.FechaCreacion,
                liquidacion.CreadoPorUsuarioId,
                liquidacion.CreadoPorUsuario == null ? string.Empty : liquidacion.CreadoPorUsuario.Apellido + ", " + liquidacion.CreadoPorUsuario.Nombre,
                liquidacion.FechaAnulacion,
                liquidacion.AnuladoPorUsuarioId,
                liquidacion.AnuladoPorUsuario == null ? null : liquidacion.AnuladoPorUsuario.Apellido + ", " + liquidacion.AnuladoPorUsuario.Nombre,
                liquidacion.MotivoAnulacion,
                new LiquidacionSolicitudHoraExtraDto(
                    liquidacion.SolicitudHoraExtra!.Id,
                    liquidacion.SolicitudHoraExtra.Fecha,
                    liquidacion.SolicitudHoraExtra.HoraEntrada,
                    liquidacion.SolicitudHoraExtra.HoraSalida,
                    liquidacion.SolicitudHoraExtra.CantidadMinutos,
                    liquidacion.SolicitudHoraExtra.HoraEntradaReal,
                    liquidacion.SolicitudHoraExtra.HoraSalidaReal,
                    liquidacion.SolicitudHoraExtra.CantidadMinutosReal,
                    liquidacion.SolicitudHoraExtra.TipoCompensacion,
                    liquidacion.SolicitudHoraExtra.Estado,
                    liquidacion.SolicitudHoraExtra.FechaCumplimiento)));
    }

    private static bool TryGetPeriodoRange(string? periodo, out DateTime from, out DateTime to)
    {
        from = default;
        to = default;

        if (string.IsNullOrWhiteSpace(periodo))
        {
            return false;
        }

        var normalized = periodo.Trim();
        if (!DateTime.TryParseExact(
            normalized + "-01",
            "yyyy-MM-dd",
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None,
            out from))
        {
            return false;
        }

        to = from.AddMonths(1);
        return true;
    }
}
