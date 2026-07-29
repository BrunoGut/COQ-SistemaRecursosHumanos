using Application.Notificaciones;
using Domain.Entities;

namespace Application.Common.Contracts;

public interface INotificacionQueries
{
    Task<Notificacion?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<NotificacionDetailsDto?> GetMineDetailsByIdAsync(int id, int usuarioDestinatarioId, CancellationToken cancellationToken);
    Task<List<NotificacionListItemDto>> ListMineAsync(int usuarioDestinatarioId, NotificacionFilter filter, bool incluirArchivadas, CancellationToken cancellationToken);
    Task<int> CountUnreadMineAsync(int usuarioDestinatarioId, CancellationToken cancellationToken);
}
