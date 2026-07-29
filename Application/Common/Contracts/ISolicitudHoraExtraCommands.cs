using Domain.Entities;

namespace Application.Common.Contracts;

public interface ISolicitudHoraExtraCommands
{
    Task AddAsync(SolicitudHoraExtra solicitud, HistorialSolicitudHoraExtra historial, CancellationToken cancellationToken);
    Task UpdateAsync(SolicitudHoraExtra solicitud, IReadOnlyCollection<HistorialSolicitudHoraExtra> historial, CancellationToken cancellationToken);
    Task UpdateWithBancoMovimientoAsync(SolicitudHoraExtra solicitud, IReadOnlyCollection<HistorialSolicitudHoraExtra> historial, MovimientoBancoHoras movimiento, CancellationToken cancellationToken);
}
