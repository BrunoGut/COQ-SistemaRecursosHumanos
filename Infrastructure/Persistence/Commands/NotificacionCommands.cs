using Application.Common.Contracts;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Commands;

internal sealed class NotificacionCommands : INotificacionCommands
{
    private readonly ApplicationDbContext _context;

    public NotificacionCommands(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddRangeAsync(IReadOnlyCollection<Notificacion> notificaciones, CancellationToken cancellationToken)
    {
        if (notificaciones.Count == 0)
        {
            return;
        }

        await _context.Notificaciones.AddRangeAsync(notificaciones, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Notificacion notificacion, CancellationToken cancellationToken)
    {
        var actual = await _context.Notificaciones.FirstAsync(item => item.Id == notificacion.Id, cancellationToken);

        actual.UsuarioDestinatarioId = notificacion.UsuarioDestinatarioId;
        actual.Tipo = notificacion.Tipo;
        actual.Titulo = notificacion.Titulo;
        actual.Mensaje = notificacion.Mensaje;
        actual.EntidadRelacionada = notificacion.EntidadRelacionada;
        actual.EntidadRelacionadaId = notificacion.EntidadRelacionadaId;
        actual.FechaCreacion = notificacion.FechaCreacion;
        actual.FechaLectura = notificacion.FechaLectura;
        actual.FechaArchivado = notificacion.FechaArchivado;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkAllAsReadAsync(int usuarioDestinatarioId, DateTime fechaLectura, CancellationToken cancellationToken)
    {
        await _context.Notificaciones
            .Where(notificacion =>
                notificacion.UsuarioDestinatarioId == usuarioDestinatarioId &&
                !notificacion.FechaLectura.HasValue &&
                !notificacion.FechaArchivado.HasValue)
            .ExecuteUpdateAsync(setters => setters.SetProperty(notificacion => notificacion.FechaLectura, fechaLectura), cancellationToken);
    }
}
