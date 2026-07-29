using Application.Common.Contracts;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Commands;

internal sealed class BancoHorasCommands : IBancoHorasCommands
{
    private readonly ApplicationDbContext _context;

    public BancoHorasCommands(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(MovimientoBancoHoras movimiento, CancellationToken cancellationToken)
    {
        await _context.MovimientosBancoHoras.AddAsync(movimiento, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(MovimientoBancoHoras movimiento, CancellationToken cancellationToken)
    {
        var actual = await _context.MovimientosBancoHoras.FirstAsync(item => item.Id == movimiento.Id, cancellationToken);

        actual.EmpleadoId = movimiento.EmpleadoId;
        actual.SolicitudHoraExtraId = movimiento.SolicitudHoraExtraId;
        actual.SolicitudUsoHorasCompensatoriasId = movimiento.SolicitudUsoHorasCompensatoriasId;
        actual.TipoMovimiento = movimiento.TipoMovimiento;
        actual.CantidadMinutos = movimiento.CantidadMinutos;
        actual.FechaMovimiento = movimiento.FechaMovimiento;
        actual.Motivo = movimiento.Motivo;
        actual.Observaciones = movimiento.Observaciones;
        actual.CreadoPorUsuarioId = movimiento.CreadoPorUsuarioId;
        actual.FechaCreacion = movimiento.FechaCreacion;
        actual.Anulado = movimiento.Anulado;
        actual.AnuladoPorUsuarioId = movimiento.AnuladoPorUsuarioId;
        actual.FechaAnulacion = movimiento.FechaAnulacion;
        actual.MotivoAnulacion = movimiento.MotivoAnulacion;
        actual.MovimientoRelacionadoId = movimiento.MovimientoRelacionadoId;

        await _context.SaveChangesAsync(cancellationToken);
    }
}
