using Application.Common.Contracts;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Commands;

internal sealed class SolicitudHoraExtraCommands : ISolicitudHoraExtraCommands
{
    private readonly ApplicationDbContext _context;

    public SolicitudHoraExtraCommands(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(SolicitudHoraExtra solicitud, HistorialSolicitudHoraExtra historial, CancellationToken cancellationToken)
    {
        await _context.SolicitudesHorasExtras.AddAsync(solicitud, cancellationToken);
        await _context.HistorialSolicitudesHorasExtras.AddAsync(historial, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(SolicitudHoraExtra solicitud, IReadOnlyCollection<HistorialSolicitudHoraExtra> historial, CancellationToken cancellationToken)
    {
        var actual = await _context.SolicitudesHorasExtras.FirstAsync(item => item.Id == solicitud.Id, cancellationToken);

        actual.EmpleadoId = solicitud.EmpleadoId;
        actual.SectorId = solicitud.SectorId;
        actual.JefeSectorAprobadorId = solicitud.JefeSectorAprobadorId;
        actual.EstadoAprobacionJefeSector = solicitud.EstadoAprobacionJefeSector;
        actual.FechaAprobacionJefeSector = solicitud.FechaAprobacionJefeSector;
        actual.MotivoRechazoJefeSector = solicitud.MotivoRechazoJefeSector;
        actual.UsuarioRrhhAprobadorId = solicitud.UsuarioRrhhAprobadorId;
        actual.EstadoAprobacionRrhh = solicitud.EstadoAprobacionRrhh;
        actual.FechaAprobacionRrhh = solicitud.FechaAprobacionRrhh;
        actual.MotivoRechazoRrhh = solicitud.MotivoRechazoRrhh;
        actual.Fecha = solicitud.Fecha;
        actual.HoraEntrada = solicitud.HoraEntrada;
        actual.HoraSalida = solicitud.HoraSalida;
        actual.CantidadMinutos = solicitud.CantidadMinutos;
        actual.DescripcionTareas = solicitud.DescripcionTareas;
        actual.TipoCompensacion = solicitud.TipoCompensacion;
        actual.Estado = solicitud.Estado;
        actual.ObservacionesEmpleado = solicitud.ObservacionesEmpleado;
        actual.FechaSolicitud = solicitud.FechaSolicitud;
        actual.FechaCancelacion = solicitud.FechaCancelacion;
        actual.CanceladoPorUsuarioId = solicitud.CanceladoPorUsuarioId;
        actual.MotivoCancelacion = solicitud.MotivoCancelacion;
        actual.HoraEntradaReal = solicitud.HoraEntradaReal;
        actual.HoraSalidaReal = solicitud.HoraSalidaReal;
        actual.CantidadMinutosReal = solicitud.CantidadMinutosReal;
        actual.FechaCumplimiento = solicitud.FechaCumplimiento;
        actual.CumplimientoConfirmadoPorUsuarioId = solicitud.CumplimientoConfirmadoPorUsuarioId;

        if (historial.Count > 0)
        {
            await _context.HistorialSolicitudesHorasExtras.AddRangeAsync(historial, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateWithBancoMovimientoAsync(SolicitudHoraExtra solicitud, IReadOnlyCollection<HistorialSolicitudHoraExtra> historial, MovimientoBancoHoras movimiento, CancellationToken cancellationToken)
    {
        var actual = await _context.SolicitudesHorasExtras.FirstAsync(item => item.Id == solicitud.Id, cancellationToken);

        actual.EmpleadoId = solicitud.EmpleadoId;
        actual.SectorId = solicitud.SectorId;
        actual.JefeSectorAprobadorId = solicitud.JefeSectorAprobadorId;
        actual.EstadoAprobacionJefeSector = solicitud.EstadoAprobacionJefeSector;
        actual.FechaAprobacionJefeSector = solicitud.FechaAprobacionJefeSector;
        actual.MotivoRechazoJefeSector = solicitud.MotivoRechazoJefeSector;
        actual.UsuarioRrhhAprobadorId = solicitud.UsuarioRrhhAprobadorId;
        actual.EstadoAprobacionRrhh = solicitud.EstadoAprobacionRrhh;
        actual.FechaAprobacionRrhh = solicitud.FechaAprobacionRrhh;
        actual.MotivoRechazoRrhh = solicitud.MotivoRechazoRrhh;
        actual.Fecha = solicitud.Fecha;
        actual.HoraEntrada = solicitud.HoraEntrada;
        actual.HoraSalida = solicitud.HoraSalida;
        actual.CantidadMinutos = solicitud.CantidadMinutos;
        actual.DescripcionTareas = solicitud.DescripcionTareas;
        actual.TipoCompensacion = solicitud.TipoCompensacion;
        actual.Estado = solicitud.Estado;
        actual.ObservacionesEmpleado = solicitud.ObservacionesEmpleado;
        actual.FechaSolicitud = solicitud.FechaSolicitud;
        actual.FechaCancelacion = solicitud.FechaCancelacion;
        actual.CanceladoPorUsuarioId = solicitud.CanceladoPorUsuarioId;
        actual.MotivoCancelacion = solicitud.MotivoCancelacion;
        actual.HoraEntradaReal = solicitud.HoraEntradaReal;
        actual.HoraSalidaReal = solicitud.HoraSalidaReal;
        actual.CantidadMinutosReal = solicitud.CantidadMinutosReal;
        actual.FechaCumplimiento = solicitud.FechaCumplimiento;
        actual.CumplimientoConfirmadoPorUsuarioId = solicitud.CumplimientoConfirmadoPorUsuarioId;

        if (historial.Count > 0)
        {
            await _context.HistorialSolicitudesHorasExtras.AddRangeAsync(historial, cancellationToken);
        }

        await _context.MovimientosBancoHoras.AddAsync(movimiento, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
