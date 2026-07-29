using Application.Common.Contracts;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Commands;

internal sealed class LiquidacionHoraExtraCommands : ILiquidacionHoraExtraCommands
{
    private readonly ApplicationDbContext _context;

    public LiquidacionHoraExtraCommands(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(LiquidacionHoraExtra liquidacion, CancellationToken cancellationToken)
    {
        await _context.LiquidacionesHorasExtras.AddAsync(liquidacion, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(LiquidacionHoraExtra liquidacion, CancellationToken cancellationToken)
    {
        var actual = await _context.LiquidacionesHorasExtras.FirstAsync(item => item.Id == liquidacion.Id, cancellationToken);
        ApplyChanges(actual, liquidacion);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpsertRangeAsync(IReadOnlyCollection<LiquidacionHoraExtra> liquidaciones, CancellationToken cancellationToken)
    {
        foreach (var liquidacion in liquidaciones)
        {
            if (liquidacion.Id == 0)
            {
                await _context.LiquidacionesHorasExtras.AddAsync(liquidacion, cancellationToken);
                continue;
            }

            var actual = await _context.LiquidacionesHorasExtras.FirstAsync(item => item.Id == liquidacion.Id, cancellationToken);
            ApplyChanges(actual, liquidacion);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    private static void ApplyChanges(LiquidacionHoraExtra actual, LiquidacionHoraExtra liquidacion)
    {
        actual.SolicitudHoraExtraId = liquidacion.SolicitudHoraExtraId;
        actual.EmpleadoId = liquidacion.EmpleadoId;
        actual.Periodo = liquidacion.Periodo;
        actual.CantidadMinutos = liquidacion.CantidadMinutos;
        actual.Estado = liquidacion.Estado;
        actual.FechaProcesamiento = liquidacion.FechaProcesamiento;
        actual.ProcesadoPorUsuarioId = liquidacion.ProcesadoPorUsuarioId;
        actual.Observaciones = liquidacion.Observaciones;
        actual.FechaCreacion = liquidacion.FechaCreacion;
        actual.CreadoPorUsuarioId = liquidacion.CreadoPorUsuarioId;
        actual.FechaAnulacion = liquidacion.FechaAnulacion;
        actual.AnuladoPorUsuarioId = liquidacion.AnuladoPorUsuarioId;
        actual.MotivoAnulacion = liquidacion.MotivoAnulacion;
    }
}
