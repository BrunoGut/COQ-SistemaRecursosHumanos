using Application.Common.Contracts;
using Application.Common.Exceptions;
using Domain.Entities;

namespace Application.Notificaciones;

internal sealed class NotificacionService : INotificacionService
{
    private readonly INotificacionCommands _commands;
    private readonly INotificacionQueries _queries;

    public NotificacionService(INotificacionQueries queries, INotificacionCommands commands)
    {
        _queries = queries;
        _commands = commands;
    }

    public async Task<IReadOnlyCollection<NotificacionListItemDto>> ListMineAsync(NotificacionFilter filter, NotificacionActor actor, CancellationToken cancellationToken)
    {
        return await _queries.ListMineAsync(actor.UsuarioId, filter, incluirArchivadas: false, cancellationToken);
    }

    public async Task<NotificacionesNoLeidasDto> CountUnreadMineAsync(NotificacionActor actor, CancellationToken cancellationToken)
    {
        var total = await _queries.CountUnreadMineAsync(actor.UsuarioId, cancellationToken);
        return new NotificacionesNoLeidasDto(total);
    }

    public async Task<NotificacionDetailsDto> GetMineByIdAsync(int id, NotificacionActor actor, CancellationToken cancellationToken)
    {
        return await _queries.GetMineDetailsByIdAsync(id, actor.UsuarioId, cancellationToken)
            ?? throw new NotFoundException("Notificacion no encontrada.");
    }

    public async Task MarkAsReadAsync(int id, NotificacionActor actor, CancellationToken cancellationToken)
    {
        var notificacion = await GetMineEntityOrThrowAsync(id, actor, cancellationToken);
        if (notificacion.FechaLectura.HasValue)
        {
            return;
        }

        notificacion.FechaLectura = DateTime.UtcNow;
        await _commands.UpdateAsync(notificacion, cancellationToken);
    }

    public async Task MarkAllAsReadAsync(NotificacionActor actor, CancellationToken cancellationToken)
    {
        await _commands.MarkAllAsReadAsync(actor.UsuarioId, DateTime.UtcNow, cancellationToken);
    }

    public async Task ArchiveAsync(int id, NotificacionActor actor, CancellationToken cancellationToken)
    {
        var notificacion = await GetMineEntityOrThrowAsync(id, actor, cancellationToken);
        if (notificacion.FechaArchivado.HasValue)
        {
            return;
        }

        notificacion.FechaArchivado = DateTime.UtcNow;
        await _commands.UpdateAsync(notificacion, cancellationToken);
    }

    public async Task<IReadOnlyCollection<NotificacionListItemDto>> ListArchivedMineAsync(NotificacionFilter filter, NotificacionActor actor, CancellationToken cancellationToken)
    {
        return await _queries.ListMineAsync(actor.UsuarioId, filter, incluirArchivadas: true, cancellationToken);
    }

    private async Task<Notificacion> GetMineEntityOrThrowAsync(int id, NotificacionActor actor, CancellationToken cancellationToken)
    {
        var notificacion = await _queries.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Notificacion no encontrada.");

        if (notificacion.UsuarioDestinatarioId != actor.UsuarioId)
        {
            throw new NotFoundException("Notificacion no encontrada.");
        }

        return notificacion;
    }
}
