using Application.Common.Contracts;
using Application.SolicitudesUsoHorasCompensatorias;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Queries;

internal sealed class SolicitudUsoHorasCompensatoriasQueries : ISolicitudUsoHorasCompensatoriasQueries
{
    private readonly ApplicationDbContext _context;

    public SolicitudUsoHorasCompensatoriasQueries(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<SolicitudUsoHorasCompensatorias?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return _context.SolicitudesUsoHorasCompensatorias
            .AsNoTracking()
            .FirstOrDefaultAsync(solicitud => solicitud.Id == id, cancellationToken);
    }

    public Task<SolicitudUsoHorasCompensatoriasDetailsDto?> GetDetailsAsync(int id, CancellationToken cancellationToken)
    {
        return _context.SolicitudesUsoHorasCompensatorias
            .AsNoTracking()
            .Where(solicitud => solicitud.Id == id)
            .Select(solicitud => new SolicitudUsoHorasCompensatoriasDetailsDto(
                solicitud.Id,
                solicitud.EmpleadoId,
                solicitud.Empleado!.Apellido + ", " + solicitud.Empleado.Nombre,
                solicitud.Empleado.Legajo,
                solicitud.SectorId,
                solicitud.Sector!.Nombre,
                solicitud.JefeResponsableId,
                solicitud.JefeResponsable == null ? null : solicitud.JefeResponsable.Apellido + ", " + solicitud.JefeResponsable.Nombre,
                solicitud.Fecha,
                solicitud.HoraDesde,
                solicitud.HoraHasta,
                solicitud.CantidadMinutos,
                solicitud.Motivo,
                solicitud.ObservacionesEmpleado,
                solicitud.Estado,
                solicitud.FechaSolicitud,
                solicitud.FechaResolucion,
                solicitud.ResueltoPorUsuarioId,
                solicitud.ResueltoPorUsuario == null ? null : solicitud.ResueltoPorUsuario.Apellido + ", " + solicitud.ResueltoPorUsuario.Nombre,
                solicitud.MotivoRechazo,
                solicitud.FechaCancelacion,
                solicitud.CanceladoPorUsuarioId,
                solicitud.CanceladoPorUsuario == null ? null : solicitud.CanceladoPorUsuario.Apellido + ", " + solicitud.CanceladoPorUsuario.Nombre,
                solicitud.MotivoCancelacion,
                solicitud.MovimientoBancoHorasId,
                solicitud.MovimientoBancoHoras == null
                    ? null
                    : new BancoMovimientoUsoHorasCompensatoriasDto(
                        solicitud.MovimientoBancoHoras.Id,
                        solicitud.MovimientoBancoHoras.EmpleadoId,
                        solicitud.MovimientoBancoHoras.TipoMovimiento,
                        solicitud.MovimientoBancoHoras.CantidadMinutos,
                        solicitud.MovimientoBancoHoras.TipoMovimiento == TipoMovimientoBancoHoras.Credito || solicitud.MovimientoBancoHoras.TipoMovimiento == TipoMovimientoBancoHoras.AjustePositivo
                            ? solicitud.MovimientoBancoHoras.CantidadMinutos
                            : -solicitud.MovimientoBancoHoras.CantidadMinutos,
                        solicitud.MovimientoBancoHoras.FechaMovimiento,
                        solicitud.MovimientoBancoHoras.Motivo,
                        solicitud.MovimientoBancoHoras.Anulado,
                        solicitud.MovimientoBancoHoras.MovimientoRelacionadoId),
                solicitud.Historial
                    .OrderBy(historial => historial.FechaHora)
                    .Select(historial => new HistorialSolicitudUsoHorasCompensatoriasDto(
                        historial.Id,
                        historial.SolicitudUsoHorasCompensatoriasId,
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

    public Task<List<SolicitudUsoHorasCompensatoriasListItemDto>> ListMineAsync(int empleadoId, SolicitudUsoHorasCompensatoriasEmpleadoFilter filter, CancellationToken cancellationToken)
    {
        var query = BaseListQuery().Where(solicitud => solicitud.EmpleadoId == empleadoId);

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

        return ProjectList(query).ToListAsync(cancellationToken);
    }

    public Task<List<SolicitudUsoHorasCompensatoriasListItemDto>> ListPendingForBossAsync(int jefeId, SolicitudUsoHorasCompensatoriasJefeFilter filter, CancellationToken cancellationToken)
    {
        var query = BaseListQuery()
            .Where(solicitud => solicitud.Estado == EstadoSolicitudUsoHorasCompensatorias.Pendiente)
            .Where(solicitud => solicitud.Empleado != null &&
                solicitud.Empleado.JefesAsignados.Any(usuarioJefe => usuarioJefe.JefeId == jefeId && usuarioJefe.Activo));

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

        if (filter.Fecha.HasValue)
        {
            query = query.Where(solicitud => solicitud.Fecha == filter.Fecha.Value);
        }

        return ProjectList(query).ToListAsync(cancellationToken);
    }

    public Task<List<SolicitudUsoHorasCompensatoriasListItemDto>> ListAllAsync(SolicitudUsoHorasCompensatoriasAdminFilter filter, CancellationToken cancellationToken)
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

        return ProjectList(query).ToListAsync(cancellationToken);
    }

    private IQueryable<SolicitudUsoHorasCompensatorias> BaseListQuery()
    {
        return _context.SolicitudesUsoHorasCompensatorias.AsNoTracking();
    }

    private static IQueryable<SolicitudUsoHorasCompensatoriasListItemDto> ProjectList(IQueryable<SolicitudUsoHorasCompensatorias> query)
    {
        return query
            .OrderByDescending(solicitud => solicitud.Fecha)
            .ThenByDescending(solicitud => solicitud.Id)
            .Select(solicitud => new SolicitudUsoHorasCompensatoriasListItemDto(
                solicitud.Id,
                solicitud.EmpleadoId,
                solicitud.Empleado!.Apellido + ", " + solicitud.Empleado.Nombre,
                solicitud.Empleado.Legajo,
                solicitud.SectorId,
                solicitud.Sector!.Nombre,
                solicitud.Fecha,
                solicitud.HoraDesde,
                solicitud.HoraHasta,
                solicitud.CantidadMinutos,
                solicitud.Motivo,
                solicitud.Estado,
                solicitud.FechaSolicitud,
                solicitud.JefeResponsableId));
    }
}
