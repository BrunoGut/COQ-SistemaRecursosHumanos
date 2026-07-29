using Domain.Entities;
using Domain.Enums;

namespace Application.Notificaciones;

internal static class NotificacionFactory
{
    public static IReadOnlyCollection<Notificacion> CreateMany(
        IEnumerable<int> usuarioDestinatarioIds,
        TipoNotificacion tipo,
        string titulo,
        string mensaje,
        string? entidadRelacionada,
        int? entidadRelacionadaId,
        DateTime utcNow)
    {
        return usuarioDestinatarioIds
            .Where(id => id > 0)
            .Distinct()
            .Select(usuarioId => new Notificacion
            {
                UsuarioDestinatarioId = usuarioId,
                Tipo = tipo,
                Titulo = titulo,
                Mensaje = mensaje,
                EntidadRelacionada = entidadRelacionada,
                EntidadRelacionadaId = entidadRelacionadaId,
                FechaCreacion = utcNow
            })
            .ToList();
    }
}
