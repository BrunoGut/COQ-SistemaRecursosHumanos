using Application.Common.Contracts;
using Application.Notificaciones;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Queries;

internal sealed class NotificacionQueries : INotificacionQueries
{
    private readonly ApplicationDbContext _context;

    public NotificacionQueries(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<Notificacion?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return _context.Notificaciones
            .AsNoTracking()
            .FirstOrDefaultAsync(notificacion => notificacion.Id == id, cancellationToken);
    }

    public Task<NotificacionDetailsDto?> GetMineDetailsByIdAsync(int id, int usuarioDestinatarioId, CancellationToken cancellationToken)
    {
        return _context.Notificaciones
            .AsNoTracking()
            .Where(notificacion => notificacion.Id == id && notificacion.UsuarioDestinatarioId == usuarioDestinatarioId)
            .Select(notificacion => new NotificacionDetailsDto(
                notificacion.Id,
                notificacion.UsuarioDestinatarioId,
                notificacion.Tipo,
                notificacion.Titulo,
                notificacion.Mensaje,
                notificacion.EntidadRelacionada,
                notificacion.EntidadRelacionadaId,
                notificacion.FechaCreacion,
                notificacion.FechaLectura,
                notificacion.FechaArchivado,
                notificacion.FechaLectura.HasValue,
                notificacion.FechaArchivado.HasValue))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<List<NotificacionListItemDto>> ListMineAsync(int usuarioDestinatarioId, NotificacionFilter filter, bool incluirArchivadas, CancellationToken cancellationToken)
    {
        var query = ApplyFilters(_context.Notificaciones.AsNoTracking(), filter)
            .Where(notificacion => notificacion.UsuarioDestinatarioId == usuarioDestinatarioId);

        query = incluirArchivadas
            ? query.Where(notificacion => notificacion.FechaArchivado.HasValue)
            : query.Where(notificacion => !notificacion.FechaArchivado.HasValue);

        return query
            .OrderByDescending(notificacion => notificacion.FechaCreacion)
            .ThenByDescending(notificacion => notificacion.Id)
            .Select(notificacion => new NotificacionListItemDto(
                notificacion.Id,
                notificacion.Tipo,
                notificacion.Titulo,
                notificacion.Mensaje,
                notificacion.EntidadRelacionada,
                notificacion.EntidadRelacionadaId,
                notificacion.FechaCreacion,
                notificacion.FechaLectura,
                notificacion.FechaLectura.HasValue))
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountUnreadMineAsync(int usuarioDestinatarioId, CancellationToken cancellationToken)
    {
        return _context.Notificaciones
            .AsNoTracking()
            .CountAsync(notificacion =>
                notificacion.UsuarioDestinatarioId == usuarioDestinatarioId &&
                !notificacion.FechaLectura.HasValue &&
                !notificacion.FechaArchivado.HasValue,
                cancellationToken);
    }

    private static IQueryable<Notificacion> ApplyFilters(IQueryable<Notificacion> query, NotificacionFilter filter)
    {
        if (filter.Leida.HasValue)
        {
            query = filter.Leida.Value
                ? query.Where(notificacion => notificacion.FechaLectura.HasValue)
                : query.Where(notificacion => !notificacion.FechaLectura.HasValue);
        }

        if (filter.Tipo.HasValue)
        {
            query = query.Where(notificacion => notificacion.Tipo == filter.Tipo.Value);
        }

        if (filter.FechaDesde.HasValue)
        {
            var from = filter.FechaDesde.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(notificacion => notificacion.FechaCreacion >= from);
        }

        if (filter.FechaHasta.HasValue)
        {
            var to = filter.FechaHasta.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(notificacion => notificacion.FechaCreacion < to);
        }

        if (!string.IsNullOrWhiteSpace(filter.EntidadRelacionada))
        {
            var entidadRelacionada = filter.EntidadRelacionada.Trim();
            query = query.Where(notificacion => notificacion.EntidadRelacionada == entidadRelacionada);
        }

        if (filter.EntidadRelacionadaId.HasValue)
        {
            query = query.Where(notificacion => notificacion.EntidadRelacionadaId == filter.EntidadRelacionadaId.Value);
        }

        return query;
    }
}
