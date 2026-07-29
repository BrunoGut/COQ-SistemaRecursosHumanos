using Domain.Entities;

namespace Application.Common.Contracts;

public interface INotificacionCommands
{
    Task AddRangeAsync(IReadOnlyCollection<Notificacion> notificaciones, CancellationToken cancellationToken);
    Task UpdateAsync(Notificacion notificacion, CancellationToken cancellationToken);
    Task MarkAllAsReadAsync(int usuarioDestinatarioId, DateTime fechaLectura, CancellationToken cancellationToken);
}
