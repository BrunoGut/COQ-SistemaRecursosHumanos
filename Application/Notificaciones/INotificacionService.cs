namespace Application.Notificaciones;

public interface INotificacionService
{
    Task<IReadOnlyCollection<NotificacionListItemDto>> ListMineAsync(NotificacionFilter filter, NotificacionActor actor, CancellationToken cancellationToken);
    Task<NotificacionesNoLeidasDto> CountUnreadMineAsync(NotificacionActor actor, CancellationToken cancellationToken);
    Task<NotificacionDetailsDto> GetMineByIdAsync(int id, NotificacionActor actor, CancellationToken cancellationToken);
    Task MarkAsReadAsync(int id, NotificacionActor actor, CancellationToken cancellationToken);
    Task MarkAllAsReadAsync(NotificacionActor actor, CancellationToken cancellationToken);
    Task ArchiveAsync(int id, NotificacionActor actor, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<NotificacionListItemDto>> ListArchivedMineAsync(NotificacionFilter filter, NotificacionActor actor, CancellationToken cancellationToken);
}
