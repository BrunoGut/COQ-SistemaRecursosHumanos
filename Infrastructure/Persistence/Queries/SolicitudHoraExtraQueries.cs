using Application.Common.Contracts;
using Application.SolicitudesHorasExtras;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Queries;

internal sealed class SolicitudHoraExtraQueries : ISolicitudHoraExtraQueries
{
    private readonly ApplicationDbContext _context;

    public SolicitudHoraExtraQueries(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<SolicitudHoraExtra?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return _context.SolicitudesHorasExtras
            .AsNoTracking()
            .FirstOrDefaultAsync(solicitud => solicitud.Id == id, cancellationToken);
    }

    public async Task<SolicitudHoraExtraDetailsDto?> GetDetailsAsync(int id, CancellationToken cancellationToken)
    {
        return await _context.SolicitudesHorasExtras
            .AsNoTracking()
            .Where(solicitud => solicitud.Id == id)
            .Select(solicitud => new SolicitudHoraExtraDetailsDto(
                solicitud.Id,
                solicitud.EmpleadoId,
                solicitud.Empleado!.Apellido + ", " + solicitud.Empleado.Nombre,
                solicitud.Empleado.Legajo,
                solicitud.SectorId,
                solicitud.Sector!.Nombre,
                solicitud.JefeSectorAprobadorId,
                solicitud.JefeSectorAprobador == null ? null : solicitud.JefeSectorAprobador.Apellido + ", " + solicitud.JefeSectorAprobador.Nombre,
                solicitud.EstadoAprobacionJefeSector,
                solicitud.FechaAprobacionJefeSector,
                solicitud.MotivoRechazoJefeSector,
                solicitud.UsuarioRrhhAprobadorId,
                solicitud.UsuarioRrhhAprobador == null ? null : solicitud.UsuarioRrhhAprobador.Apellido + ", " + solicitud.UsuarioRrhhAprobador.Nombre,
                solicitud.EstadoAprobacionRrhh,
                solicitud.FechaAprobacionRrhh,
                solicitud.MotivoRechazoRrhh,
                solicitud.Fecha,
                solicitud.HoraEntrada,
                solicitud.HoraSalida,
                solicitud.CantidadMinutos,
                solicitud.DescripcionTareas,
                solicitud.TipoCompensacion,
                solicitud.Estado,
                solicitud.ObservacionesEmpleado,
                solicitud.FechaSolicitud,
                solicitud.FechaCancelacion,
                solicitud.CanceladoPorUsuarioId,
                solicitud.CanceladoPorUsuario == null ? null : solicitud.CanceladoPorUsuario.Apellido + ", " + solicitud.CanceladoPorUsuario.Nombre,
                solicitud.MotivoCancelacion,
                solicitud.HoraEntradaReal,
                solicitud.HoraSalidaReal,
                solicitud.CantidadMinutosReal,
                solicitud.FechaCumplimiento,
                solicitud.CumplimientoConfirmadoPorUsuarioId,
                solicitud.CumplimientoConfirmadoPorUsuario == null ? null : solicitud.CumplimientoConfirmadoPorUsuario.Apellido + ", " + solicitud.CumplimientoConfirmadoPorUsuario.Nombre,
                solicitud.Historial
                    .OrderBy(historial => historial.FechaHora)
                    .Select(historial => new HistorialSolicitudHoraExtraDto(
                        historial.Id,
                        historial.SolicitudHoraExtraId,
                        solicitud.EmpleadoId,
                        solicitud.Empleado.Apellido + ", " + solicitud.Empleado.Nombre,
                        historial.EstadoAnterior,
                        historial.EstadoNuevo,
                        historial.Accion,
                        historial.RealizadoPorUsuarioId,
                        historial.RealizadoPorUsuario == null ? string.Empty : historial.RealizadoPorUsuario.Apellido + ", " + historial.RealizadoPorUsuario.Nombre,
                        historial.FechaHora,
                        historial.Comentario))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> ExistsOverlappingActiveAsync(int empleadoId, DateOnly fecha, TimeOnly horaEntrada, TimeOnly horaSalida, int? excludingId, CancellationToken cancellationToken)
    {
        var from = fecha.AddDays(-1);
        var to = fecha.AddDays(1);
        var requestedStart = fecha.ToDateTime(horaEntrada);
        var requestedEnd = fecha.ToDateTime(horaSalida);
        if (requestedEnd <= requestedStart)
        {
            requestedEnd = requestedEnd.AddDays(1);
        }

        var solicitudes = await _context.SolicitudesHorasExtras
            .AsNoTracking()
            .Where(solicitud => solicitud.EmpleadoId == empleadoId)
            .Where(solicitud => solicitud.Fecha >= from && solicitud.Fecha <= to)
            .Where(solicitud => !excludingId.HasValue || solicitud.Id != excludingId.Value)
            .Where(solicitud => solicitud.Estado != EstadoSolicitudHoraExtra.Rechazada && solicitud.Estado != EstadoSolicitudHoraExtra.Cancelada)
            .Select(solicitud => new
            {
                solicitud.Fecha,
                solicitud.HoraEntrada,
                solicitud.HoraSalida
            })
            .ToListAsync(cancellationToken);

        return solicitudes.Any(solicitud =>
        {
            var existingStart = solicitud.Fecha.ToDateTime(solicitud.HoraEntrada);
            var existingEnd = solicitud.Fecha.ToDateTime(solicitud.HoraSalida);
            if (existingEnd <= existingStart)
            {
                existingEnd = existingEnd.AddDays(1);
            }

            return requestedStart < existingEnd && existingStart < requestedEnd;
        });
    }

    public Task<bool> IsActiveBossOfEmployeeAsync(int jefeId, int empleadoId, CancellationToken cancellationToken)
    {
        return _context.UsuarioJefes
            .AsNoTracking()
            .AnyAsync(usuarioJefe =>
                usuarioJefe.JefeId == jefeId &&
                usuarioJefe.EmpleadoId == empleadoId &&
                usuarioJefe.Activo &&
                usuarioJefe.Jefe != null &&
                usuarioJefe.Jefe.Activo &&
                !usuarioJefe.Jefe.EliminadoLogicamente,
                cancellationToken);
    }

    public Task<List<SolicitudHoraExtraListItemDto>> ListMineAsync(int empleadoId, SolicitudHoraExtraEmpleadoFilter filter, CancellationToken cancellationToken)
    {
        var query = BaseListQuery().Where(solicitud => solicitud.EmpleadoId == empleadoId);
        query = ApplyEmployeeFilters(query, filter);
        return ProjectList(query).ToListAsync(cancellationToken);
    }

    public Task<List<SolicitudHoraExtraListItemDto>> ListPendingForBossAsync(int jefeId, SolicitudHoraExtraJefeSectorFilter filter, CancellationToken cancellationToken)
    {
        var query = BaseListQuery()
            .Where(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.PendienteAprobacionJefeSector)
            .Where(solicitud => solicitud.Empleado != null &&
                solicitud.Empleado.JefesAsignados.Any(usuarioJefe => usuarioJefe.JefeId == jefeId && usuarioJefe.Activo));

        query = ApplyBossFilters(query, filter);
        return ProjectList(query).ToListAsync(cancellationToken);
    }

    public Task<List<SolicitudHoraExtraListItemDto>> ListApprovedForBossAsync(int jefeId, SolicitudHoraExtraJefeSectorFilter filter, CancellationToken cancellationToken)
    {
        var query = BaseListQuery()
            .Where(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Aprobada)
            .Where(solicitud => solicitud.EstadoAprobacionJefeSector == EstadoAprobacionJefeSector.Aprobada)
            .Where(solicitud => solicitud.EstadoAprobacionRrhh == EstadoAprobacionRrhh.Aprobada)
            .Where(solicitud => solicitud.Empleado != null &&
                solicitud.Empleado.JefesAsignados.Any(usuarioJefe => usuarioJefe.JefeId == jefeId && usuarioJefe.Activo));

        query = ApplyBossFilters(query, filter);
        return ProjectList(query).ToListAsync(cancellationToken);
    }

    public Task<List<SolicitudHoraExtraListItemDto>> ListPendingForRrhhAsync(SolicitudHoraExtraRrhhFilter filter, CancellationToken cancellationToken)
    {
        var query = BaseListQuery()
            .Where(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.PendienteAprobacionRrhh)
            .Where(solicitud => solicitud.EstadoAprobacionJefeSector == EstadoAprobacionJefeSector.Aprobada);

        query = ApplyRrhhFilters(query, filter);
        return ProjectList(query).ToListAsync(cancellationToken);
    }

    public Task<List<SolicitudHoraExtraListItemDto>> ListApprovedForRrhhAsync(SolicitudHoraExtraRrhhFilter filter, CancellationToken cancellationToken)
    {
        var query = BaseListQuery()
            .Where(solicitud => solicitud.Estado == EstadoSolicitudHoraExtra.Aprobada)
            .Where(solicitud => solicitud.EstadoAprobacionJefeSector == EstadoAprobacionJefeSector.Aprobada)
            .Where(solicitud => solicitud.EstadoAprobacionRrhh == EstadoAprobacionRrhh.Aprobada);

        query = ApplyRrhhFilters(query, filter);
        return ProjectList(query).ToListAsync(cancellationToken);
    }

    public Task<List<SolicitudHoraExtraListItemDto>> ListAllAsync(SolicitudHoraExtraAdminFilter filter, CancellationToken cancellationToken)
    {
        var query = BaseListQuery();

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

        if (filter.JefeSectorAprobadorId.HasValue)
        {
            query = query.Where(solicitud => solicitud.JefeSectorAprobadorId == filter.JefeSectorAprobadorId.Value);
        }

        if (filter.UsuarioRrhhAprobadorId.HasValue)
        {
            query = query.Where(solicitud => solicitud.UsuarioRrhhAprobadorId == filter.UsuarioRrhhAprobadorId.Value);
        }

        if (filter.Fecha.HasValue)
        {
            query = query.Where(solicitud => solicitud.Fecha == filter.Fecha.Value);
        }

        if (filter.Estado.HasValue)
        {
            query = query.Where(solicitud => solicitud.Estado == filter.Estado.Value);
        }

        if (filter.TipoCompensacion.HasValue)
        {
            query = query.Where(solicitud => solicitud.TipoCompensacion == filter.TipoCompensacion.Value);
        }

        if (filter.EstadoAprobacionJefeSector.HasValue)
        {
            query = query.Where(solicitud => solicitud.EstadoAprobacionJefeSector == filter.EstadoAprobacionJefeSector.Value);
        }

        if (filter.EstadoAprobacionRrhh.HasValue)
        {
            query = query.Where(solicitud => solicitud.EstadoAprobacionRrhh == filter.EstadoAprobacionRrhh.Value);
        }

        if (filter.FechaSolicitud.HasValue)
        {
            var from = filter.FechaSolicitud.Value.ToDateTime(TimeOnly.MinValue);
            var to = from.AddDays(1);
            query = query.Where(solicitud => solicitud.FechaSolicitud >= from && solicitud.FechaSolicitud < to);
        }

        if (filter.FechaAprobacionJefeSector.HasValue)
        {
            var from = filter.FechaAprobacionJefeSector.Value.ToDateTime(TimeOnly.MinValue);
            var to = from.AddDays(1);
            query = query.Where(solicitud => solicitud.FechaAprobacionJefeSector.HasValue &&
                solicitud.FechaAprobacionJefeSector.Value >= from &&
                solicitud.FechaAprobacionJefeSector.Value < to);
        }

        if (filter.FechaAprobacionRrhh.HasValue)
        {
            var from = filter.FechaAprobacionRrhh.Value.ToDateTime(TimeOnly.MinValue);
            var to = from.AddDays(1);
            query = query.Where(solicitud => solicitud.FechaAprobacionRrhh.HasValue &&
                solicitud.FechaAprobacionRrhh.Value >= from &&
                solicitud.FechaAprobacionRrhh.Value < to);
        }

        return ProjectList(query).ToListAsync(cancellationToken);
    }

    public Task<List<HistorialSolicitudHoraExtraDto>> GetHistorialAsync(int solicitudId, CancellationToken cancellationToken)
    {
        return ProjectHistorial(_context.HistorialSolicitudesHorasExtras
                .AsNoTracking()
                .Where(historial => historial.SolicitudHoraExtraId == solicitudId))
            .ToListAsync(cancellationToken);
    }

    public Task<List<HistorialSolicitudHoraExtraDto>> SearchHistorialAsync(
        HistorialSolicitudHoraExtraFilter filter,
        int? jefeId,
        int registrosOmitidos,
        int maxRegistros,
        CancellationToken cancellationToken)
    {
        var query = _context.HistorialSolicitudesHorasExtras.AsNoTracking().AsQueryable();

        if (jefeId.HasValue)
        {
            query = query.Where(historial =>
                historial.SolicitudHoraExtra != null &&
                historial.SolicitudHoraExtra.Empleado != null &&
                historial.SolicitudHoraExtra.Empleado.JefesAsignados.Any(usuarioJefe =>
                    usuarioJefe.JefeId == jefeId.Value &&
                    usuarioJefe.Activo));
        }

        if (filter.EmpleadoId.HasValue)
        {
            query = query.Where(historial => historial.SolicitudHoraExtra != null && historial.SolicitudHoraExtra.EmpleadoId == filter.EmpleadoId.Value);
        }

        if (filter.RealizadoPorUsuarioId.HasValue)
        {
            query = query.Where(historial => historial.RealizadoPorUsuarioId == filter.RealizadoPorUsuarioId.Value);
        }

        if (filter.FechaDesde.HasValue)
        {
            var from = filter.FechaDesde.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(historial => historial.FechaHora >= from);
        }

        if (filter.FechaHasta.HasValue)
        {
            var to = filter.FechaHasta.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(historial => historial.FechaHora < to);
        }

        if (filter.Accion.HasValue)
        {
            query = query.Where(historial => historial.Accion == filter.Accion.Value);
        }

        if (filter.EstadoAnterior.HasValue)
        {
            query = query.Where(historial => historial.EstadoAnterior == filter.EstadoAnterior.Value);
        }

        if (filter.EstadoNuevo.HasValue)
        {
            query = query.Where(historial => historial.EstadoNuevo == filter.EstadoNuevo.Value);
        }

        return ProjectHistorial(query)
            .Skip(registrosOmitidos)
            .Take(maxRegistros)
            .ToListAsync(cancellationToken);
    }

    private IQueryable<SolicitudHoraExtra> BaseListQuery()
    {
        return _context.SolicitudesHorasExtras.AsNoTracking();
    }

    private static IQueryable<SolicitudHoraExtra> ApplyEmployeeFilters(IQueryable<SolicitudHoraExtra> query, SolicitudHoraExtraEmpleadoFilter filter)
    {
        if (filter.FechaDesde.HasValue)
        {
            query = query.Where(solicitud => solicitud.Fecha >= filter.FechaDesde.Value);
        }

        if (filter.FechaHasta.HasValue)
        {
            query = query.Where(solicitud => solicitud.Fecha <= filter.FechaHasta.Value);
        }

        if (filter.Estado.HasValue)
        {
            query = query.Where(solicitud => solicitud.Estado == filter.Estado.Value);
        }

        if (filter.TipoCompensacion.HasValue)
        {
            query = query.Where(solicitud => solicitud.TipoCompensacion == filter.TipoCompensacion.Value);
        }

        if (filter.SectorId.HasValue)
        {
            query = query.Where(solicitud => solicitud.SectorId == filter.SectorId.Value);
        }

        if (filter.EstadoAprobacionJefeSector.HasValue)
        {
            query = query.Where(solicitud => solicitud.EstadoAprobacionJefeSector == filter.EstadoAprobacionJefeSector.Value);
        }

        if (filter.EstadoAprobacionRrhh.HasValue)
        {
            query = query.Where(solicitud => solicitud.EstadoAprobacionRrhh == filter.EstadoAprobacionRrhh.Value);
        }

        return query;
    }

    private static IQueryable<SolicitudHoraExtra> ApplyBossFilters(IQueryable<SolicitudHoraExtra> query, SolicitudHoraExtraJefeSectorFilter filter)
    {
        if (filter.EmpleadoId.HasValue)
        {
            query = query.Where(solicitud => solicitud.EmpleadoId == filter.EmpleadoId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Legajo))
        {
            var legajo = filter.Legajo.Trim();
            query = query.Where(solicitud => solicitud.Empleado!.Legajo.Contains(legajo));
        }

        if (filter.Fecha.HasValue)
        {
            query = query.Where(solicitud => solicitud.Fecha == filter.Fecha.Value);
        }

        if (filter.SectorId.HasValue)
        {
            query = query.Where(solicitud => solicitud.SectorId == filter.SectorId.Value);
        }

        if (filter.TipoCompensacion.HasValue)
        {
            query = query.Where(solicitud => solicitud.TipoCompensacion == filter.TipoCompensacion.Value);
        }

        return query;
    }

    private static IQueryable<SolicitudHoraExtra> ApplyRrhhFilters(IQueryable<SolicitudHoraExtra> query, SolicitudHoraExtraRrhhFilter filter)
    {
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

        if (filter.JefeSectorAprobadorId.HasValue)
        {
            query = query.Where(solicitud => solicitud.JefeSectorAprobadorId == filter.JefeSectorAprobadorId.Value);
        }

        if (filter.Fecha.HasValue)
        {
            query = query.Where(solicitud => solicitud.Fecha == filter.Fecha.Value);
        }

        if (filter.TipoCompensacion.HasValue)
        {
            query = query.Where(solicitud => solicitud.TipoCompensacion == filter.TipoCompensacion.Value);
        }

        if (filter.FechaAprobacionJefeSector.HasValue)
        {
            var from = filter.FechaAprobacionJefeSector.Value.ToDateTime(TimeOnly.MinValue);
            var to = from.AddDays(1);
            query = query.Where(solicitud => solicitud.FechaAprobacionJefeSector.HasValue &&
                solicitud.FechaAprobacionJefeSector.Value >= from &&
                solicitud.FechaAprobacionJefeSector.Value < to);
        }

        return query;
    }

    private static IQueryable<SolicitudHoraExtra> ProjectOrder(IQueryable<SolicitudHoraExtra> query)
    {
        return query
            .OrderByDescending(solicitud => solicitud.Fecha)
            .ThenByDescending(solicitud => solicitud.Id);
    }

    private static IQueryable<SolicitudHoraExtraListItemDto> ProjectList(IQueryable<SolicitudHoraExtra> query)
    {
        return ProjectOrder(query)
            .Select(solicitud => new SolicitudHoraExtraListItemDto(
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
                solicitud.TipoCompensacion,
                solicitud.Estado,
                solicitud.EstadoAprobacionJefeSector,
                solicitud.EstadoAprobacionRrhh,
                solicitud.FechaSolicitud));
    }

    private static IQueryable<HistorialSolicitudHoraExtraDto> ProjectHistorial(IQueryable<HistorialSolicitudHoraExtra> query)
    {
        return query
            .OrderByDescending(historial => historial.FechaHora)
            .ThenByDescending(historial => historial.Id)
            .Select(historial => new HistorialSolicitudHoraExtraDto(
                historial.Id,
                historial.SolicitudHoraExtraId,
                historial.SolicitudHoraExtra!.EmpleadoId,
                historial.SolicitudHoraExtra.Empleado!.Apellido + ", " + historial.SolicitudHoraExtra.Empleado.Nombre,
                historial.EstadoAnterior,
                historial.EstadoNuevo,
                historial.Accion,
                historial.RealizadoPorUsuarioId,
                historial.RealizadoPorUsuario == null ? string.Empty : historial.RealizadoPorUsuario.Apellido + ", " + historial.RealizadoPorUsuario.Nombre,
                historial.FechaHora,
                historial.Comentario));
    }

}
