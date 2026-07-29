using Domain.Entities;

namespace Application.Common.Contracts;

public interface ISolicitudUsoHorasCompensatoriasCommands
{
    Task AddAsync(SolicitudUsoHorasCompensatorias solicitud, HistorialSolicitudUsoHorasCompensatorias historial, CancellationToken cancellationToken);
    Task UpdateAsync(SolicitudUsoHorasCompensatorias solicitud, IReadOnlyCollection<HistorialSolicitudUsoHorasCompensatorias> historial, CancellationToken cancellationToken);
    Task UpdateWithMovimientoAsync(SolicitudUsoHorasCompensatorias solicitud, IReadOnlyCollection<HistorialSolicitudUsoHorasCompensatorias> historial, MovimientoBancoHoras movimiento, CancellationToken cancellationToken);
    Task UpdateWithReversionAsync(SolicitudUsoHorasCompensatorias solicitud, IReadOnlyCollection<HistorialSolicitudUsoHorasCompensatorias> historial, MovimientoBancoHoras reversion, CancellationToken cancellationToken);
}
