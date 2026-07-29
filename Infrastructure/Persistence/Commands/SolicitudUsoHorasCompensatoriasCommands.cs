using Application.Common.Contracts;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Commands;

internal sealed class SolicitudUsoHorasCompensatoriasCommands : ISolicitudUsoHorasCompensatoriasCommands
{
    private readonly ApplicationDbContext _context;

    public SolicitudUsoHorasCompensatoriasCommands(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(SolicitudUsoHorasCompensatorias solicitud, HistorialSolicitudUsoHorasCompensatorias historial, CancellationToken cancellationToken)
    {
        await _context.SolicitudesUsoHorasCompensatorias.AddAsync(solicitud, cancellationToken);
        await _context.HistorialSolicitudesUsoHorasCompensatorias.AddAsync(historial, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(SolicitudUsoHorasCompensatorias solicitud, IReadOnlyCollection<HistorialSolicitudUsoHorasCompensatorias> historial, CancellationToken cancellationToken)
    {
        var actual = await _context.SolicitudesUsoHorasCompensatorias.FirstAsync(item => item.Id == solicitud.Id, cancellationToken);
        ApplyChanges(actual, solicitud);

        if (historial.Count > 0)
        {
            await _context.HistorialSolicitudesUsoHorasCompensatorias.AddRangeAsync(historial, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateWithMovimientoAsync(SolicitudUsoHorasCompensatorias solicitud, IReadOnlyCollection<HistorialSolicitudUsoHorasCompensatorias> historial, MovimientoBancoHoras movimiento, CancellationToken cancellationToken)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        var actual = await _context.SolicitudesUsoHorasCompensatorias.FirstAsync(item => item.Id == solicitud.Id, cancellationToken);
        ApplyChanges(actual, solicitud);

        if (historial.Count > 0)
        {
            await _context.HistorialSolicitudesUsoHorasCompensatorias.AddRangeAsync(historial, cancellationToken);
        }

        await _context.MovimientosBancoHoras.AddAsync(movimiento, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        actual.MovimientoBancoHorasId = movimiento.Id;
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task UpdateWithReversionAsync(SolicitudUsoHorasCompensatorias solicitud, IReadOnlyCollection<HistorialSolicitudUsoHorasCompensatorias> historial, MovimientoBancoHoras reversion, CancellationToken cancellationToken)
    {
        var actual = await _context.SolicitudesUsoHorasCompensatorias.FirstAsync(item => item.Id == solicitud.Id, cancellationToken);
        ApplyChanges(actual, solicitud);

        if (historial.Count > 0)
        {
            await _context.HistorialSolicitudesUsoHorasCompensatorias.AddRangeAsync(historial, cancellationToken);
        }

        await _context.MovimientosBancoHoras.AddAsync(reversion, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    private static void ApplyChanges(SolicitudUsoHorasCompensatorias actual, SolicitudUsoHorasCompensatorias solicitud)
    {
        actual.EmpleadoId = solicitud.EmpleadoId;
        actual.SectorId = solicitud.SectorId;
        actual.JefeResponsableId = solicitud.JefeResponsableId;
        actual.Fecha = solicitud.Fecha;
        actual.HoraDesde = solicitud.HoraDesde;
        actual.HoraHasta = solicitud.HoraHasta;
        actual.CantidadMinutos = solicitud.CantidadMinutos;
        actual.Motivo = solicitud.Motivo;
        actual.ObservacionesEmpleado = solicitud.ObservacionesEmpleado;
        actual.Estado = solicitud.Estado;
        actual.FechaSolicitud = solicitud.FechaSolicitud;
        actual.FechaResolucion = solicitud.FechaResolucion;
        actual.ResueltoPorUsuarioId = solicitud.ResueltoPorUsuarioId;
        actual.MotivoRechazo = solicitud.MotivoRechazo;
        actual.FechaCancelacion = solicitud.FechaCancelacion;
        actual.CanceladoPorUsuarioId = solicitud.CanceladoPorUsuarioId;
        actual.MotivoCancelacion = solicitud.MotivoCancelacion;
        actual.MovimientoBancoHorasId = solicitud.MovimientoBancoHorasId;
    }
}
