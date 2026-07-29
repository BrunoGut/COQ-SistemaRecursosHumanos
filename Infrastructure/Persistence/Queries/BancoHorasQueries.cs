using Application.BancoHoras;
using Application.Common.Contracts;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Queries;

internal sealed class BancoHorasQueries : IBancoHorasQueries
{
    private readonly ApplicationDbContext _context;

    public BancoHorasQueries(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<MovimientoBancoHoras?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return _context.MovimientosBancoHoras
            .AsNoTracking()
            .FirstOrDefaultAsync(movimiento => movimiento.Id == id, cancellationToken);
    }

    public async Task<BancoHorasMovimientoDetailsDto?> GetDetailsAsync(int id, CancellationToken cancellationToken)
    {
        var item = await ProjectMovimientos(_context.MovimientosBancoHoras
                .AsNoTracking()
                .Where(movimiento => movimiento.Id == id))
            .FirstOrDefaultAsync(cancellationToken);

        return item is null ? null : ToDetailsDto(item);
    }

    public async Task<BancoHorasSaldoDto?> GetSaldoByEmpleadoAsync(int empleadoId, CancellationToken cancellationToken)
    {
        var result = await BuildSaldosAsync(new BancoHorasSaldoFilter(null, empleadoId, null, null), cancellationToken);
        return result.FirstOrDefault();
    }

    public async Task<BancoHorasSaldoDto?> GetSaldoByEmpleadoOrLegajoAsync(int? empleadoId, string? legajo, CancellationToken cancellationToken)
    {
        var result = await BuildSaldosAsync(new BancoHorasSaldoFilter(null, empleadoId, legajo, null), cancellationToken);
        return result.FirstOrDefault();
    }

    public Task<List<BancoHorasSaldoDto>> ListSaldosAsync(BancoHorasSaldoFilter filter, CancellationToken cancellationToken)
    {
        return BuildSaldosAsync(filter, cancellationToken);
    }

    public async Task<List<BancoHorasMovimientoListItemDto>> ListMovimientosAsync(int empleadoId, BancoHorasMovimientoFilter filter, CancellationToken cancellationToken)
    {
        var query = _context.MovimientosBancoHoras
            .AsNoTracking()
            .Where(movimiento => movimiento.EmpleadoId == empleadoId);

        if (filter.FechaDesde.HasValue)
        {
            query = query.Where(movimiento => movimiento.FechaMovimiento >= filter.FechaDesde.Value);
        }

        if (filter.FechaHasta.HasValue)
        {
            query = query.Where(movimiento => movimiento.FechaMovimiento <= filter.FechaHasta.Value);
        }

        if (filter.TipoMovimiento.HasValue)
        {
            query = query.Where(movimiento => movimiento.TipoMovimiento == filter.TipoMovimiento.Value);
        }

        if (filter.SolicitudHoraExtraId.HasValue)
        {
            query = query.Where(movimiento => movimiento.SolicitudHoraExtraId == filter.SolicitudHoraExtraId.Value);
        }

        if (filter.SolicitudUsoHorasCompensatoriasId.HasValue)
        {
            query = query.Where(movimiento => movimiento.SolicitudUsoHorasCompensatoriasId == filter.SolicitudUsoHorasCompensatoriasId.Value);
        }

        if (filter.Anulado.HasValue)
        {
            query = query.Where(movimiento => movimiento.Anulado == filter.Anulado.Value);
        }

        var movimientos = await ProjectMovimientos(query
            .OrderByDescending(movimiento => movimiento.FechaMovimiento)
            .ThenByDescending(movimiento => movimiento.Id))
            .ToListAsync(cancellationToken);

        return movimientos.Select(ToListItemDto).ToList();
    }

    public async Task<int> GetSaldoMinutosAsync(int empleadoId, CancellationToken cancellationToken)
    {
        var movimientos = await _context.MovimientosBancoHoras
            .AsNoTracking()
            .Where(movimiento => movimiento.EmpleadoId == empleadoId && !movimiento.Anulado)
            .Select(movimiento => new MovimientoSaldoProjection(
                movimiento.TipoMovimiento,
                movimiento.CantidadMinutos,
                movimiento.MovimientoRelacionado == null ? null : movimiento.MovimientoRelacionado.TipoMovimiento))
            .ToListAsync(cancellationToken);

        return movimientos.Sum(movimiento => GetImpactoSaldo(movimiento.TipoMovimiento, movimiento.CantidadMinutos, movimiento.TipoMovimientoRelacionado));
    }

    public Task<bool> ExistsActiveForSolicitudHoraExtraAsync(int solicitudHoraExtraId, CancellationToken cancellationToken)
    {
        return _context.MovimientosBancoHoras
            .AsNoTracking()
            .AnyAsync(movimiento =>
                movimiento.SolicitudHoraExtraId == solicitudHoraExtraId &&
                movimiento.TipoMovimiento == TipoMovimientoBancoHoras.Credito &&
                !movimiento.Anulado,
                cancellationToken);
    }

    public Task<bool> ExistsActiveDebitoForSolicitudUsoAsync(int solicitudUsoHorasCompensatoriasId, CancellationToken cancellationToken)
    {
        return _context.MovimientosBancoHoras
            .AsNoTracking()
            .AnyAsync(movimiento =>
                movimiento.SolicitudUsoHorasCompensatoriasId == solicitudUsoHorasCompensatoriasId &&
                movimiento.TipoMovimiento == TipoMovimientoBancoHoras.Debito &&
                !movimiento.Anulado,
                cancellationToken);
    }

    public Task<MovimientoBancoHoras?> GetActiveDebitoBySolicitudUsoAsync(int solicitudUsoHorasCompensatoriasId, CancellationToken cancellationToken)
    {
        return _context.MovimientosBancoHoras
            .AsNoTracking()
            .FirstOrDefaultAsync(movimiento =>
                movimiento.SolicitudUsoHorasCompensatoriasId == solicitudUsoHorasCompensatoriasId &&
                movimiento.TipoMovimiento == TipoMovimientoBancoHoras.Debito &&
                !movimiento.Anulado,
                cancellationToken);
    }

    public Task<bool> ExistsReversionForMovimientoAsync(int movimientoId, CancellationToken cancellationToken)
    {
        return _context.MovimientosBancoHoras
            .AsNoTracking()
            .AnyAsync(movimiento =>
                movimiento.MovimientoRelacionadoId == movimientoId &&
                movimiento.TipoMovimiento == TipoMovimientoBancoHoras.Reversion &&
                !movimiento.Anulado,
                cancellationToken);
    }

    private async Task<List<BancoHorasSaldoDto>> BuildSaldosAsync(BancoHorasSaldoFilter filter, CancellationToken cancellationToken)
    {
        var empleadosQuery = _context.Usuarios
            .AsNoTracking()
            .Where(usuario => !usuario.EliminadoLogicamente && usuario.SectorId.HasValue);

        if (filter.SectorId.HasValue)
        {
            empleadosQuery = empleadosQuery.Where(usuario => usuario.SectorId == filter.SectorId.Value);
        }

        if (filter.EmpleadoId.HasValue)
        {
            empleadosQuery = empleadosQuery.Where(usuario => usuario.Id == filter.EmpleadoId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Legajo))
        {
            var legajo = filter.Legajo.Trim();
            empleadosQuery = empleadosQuery.Where(usuario => usuario.Legajo.Contains(legajo));
        }

        var empleados = await empleadosQuery
            .OrderBy(usuario => usuario.Apellido)
            .ThenBy(usuario => usuario.Nombre)
            .Select(usuario => new EmpleadoSaldoProjection(
                usuario.Id,
                usuario.Apellido + ", " + usuario.Nombre,
                usuario.Legajo,
                usuario.SectorId.GetValueOrDefault(),
                usuario.Sector!.Nombre))
            .ToListAsync(cancellationToken);

        if (empleados.Count == 0)
        {
            return [];
        }

        var empleadoIds = empleados.Select(empleado => empleado.Id).ToList();
        var movimientos = await _context.MovimientosBancoHoras
            .AsNoTracking()
            .Where(movimiento => empleadoIds.Contains(movimiento.EmpleadoId) && !movimiento.Anulado)
            .Select(movimiento => new MovimientoEmpleadoSaldoProjection(
                movimiento.EmpleadoId,
                movimiento.TipoMovimiento,
                movimiento.CantidadMinutos,
                movimiento.MovimientoRelacionado == null ? null : movimiento.MovimientoRelacionado.TipoMovimiento))
            .ToListAsync(cancellationToken);

        var movimientosPorEmpleado = movimientos
            .GroupBy(movimiento => movimiento.EmpleadoId)
            .ToDictionary(group => group.Key, group => group.ToList());

        var saldos = empleados
            .Select(empleado =>
            {
                movimientosPorEmpleado.TryGetValue(empleado.Id, out var movimientosEmpleado);
                movimientosEmpleado ??= [];
                var impactos = movimientosEmpleado
                    .Select(movimiento => GetImpactoSaldo(movimiento.TipoMovimiento, movimiento.CantidadMinutos, movimiento.TipoMovimientoRelacionado))
                    .ToList();
                var saldo = impactos.Sum();
                var creditos = impactos.Where(impacto => impacto > 0).Sum();
                var debitos = impactos.Where(impacto => impacto < 0).Sum(impacto => Math.Abs(impacto));

                return new BancoHorasSaldoDto(
                    empleado.Id,
                    empleado.Empleado,
                    empleado.Legajo,
                    empleado.SectorId,
                    empleado.Sector,
                    saldo,
                    FormatMinutes(saldo),
                    creditos,
                    debitos);
            })
            .ToList();

        if (filter.EstadoSaldo.HasValue)
        {
            saldos = filter.EstadoSaldo.Value switch
            {
                EstadoSaldoBancoHoras.Positivo => saldos.Where(saldo => saldo.SaldoTotalMinutos > 0).ToList(),
                EstadoSaldoBancoHoras.Cero => saldos.Where(saldo => saldo.SaldoTotalMinutos == 0).ToList(),
                EstadoSaldoBancoHoras.Negativo => saldos.Where(saldo => saldo.SaldoTotalMinutos < 0).ToList(),
                _ => saldos
            };
        }

        return saldos;
    }

    private static IQueryable<MovimientoBancoHorasProjection> ProjectMovimientos(IQueryable<MovimientoBancoHoras> query)
    {
        return query
            .Where(movimiento => movimiento.Empleado != null && movimiento.Empleado.SectorId.HasValue)
            .Select(movimiento => new MovimientoBancoHorasProjection(
                movimiento.Id,
                movimiento.EmpleadoId,
                movimiento.Empleado!.Apellido + ", " + movimiento.Empleado.Nombre,
                movimiento.Empleado.Legajo,
                movimiento.Empleado.SectorId!.Value,
                movimiento.Empleado.Sector!.Nombre,
                movimiento.TipoMovimiento,
                movimiento.CantidadMinutos,
                movimiento.MovimientoRelacionado == null ? null : movimiento.MovimientoRelacionado.TipoMovimiento,
                movimiento.FechaMovimiento,
                movimiento.Motivo,
                movimiento.Observaciones,
                movimiento.CreadoPorUsuarioId,
                movimiento.CreadoPorUsuario == null ? string.Empty : movimiento.CreadoPorUsuario.Apellido + ", " + movimiento.CreadoPorUsuario.Nombre,
                movimiento.FechaCreacion,
                movimiento.Anulado,
                movimiento.AnuladoPorUsuarioId,
                movimiento.AnuladoPorUsuario == null ? null : movimiento.AnuladoPorUsuario.Apellido + ", " + movimiento.AnuladoPorUsuario.Nombre,
                movimiento.FechaAnulacion,
                movimiento.MotivoAnulacion,
                movimiento.SolicitudHoraExtraId,
                movimiento.SolicitudUsoHorasCompensatoriasId,
                movimiento.MovimientoRelacionadoId));
    }

    private static BancoHorasMovimientoListItemDto ToListItemDto(MovimientoBancoHorasProjection movimiento)
    {
        return new BancoHorasMovimientoListItemDto(
            movimiento.Id,
            movimiento.EmpleadoId,
            movimiento.Empleado,
            movimiento.Legajo,
            movimiento.TipoMovimiento,
            movimiento.CantidadMinutos,
            GetImpactoSaldo(movimiento.TipoMovimiento, movimiento.CantidadMinutos, movimiento.TipoMovimientoRelacionado),
            movimiento.FechaMovimiento,
            movimiento.Motivo,
            movimiento.Anulado,
            movimiento.SolicitudHoraExtraId,
            movimiento.SolicitudUsoHorasCompensatoriasId,
            movimiento.MovimientoRelacionadoId);
    }

    private static BancoHorasMovimientoDetailsDto ToDetailsDto(MovimientoBancoHorasProjection movimiento)
    {
        return new BancoHorasMovimientoDetailsDto(
            movimiento.Id,
            movimiento.EmpleadoId,
            movimiento.Empleado,
            movimiento.Legajo,
            movimiento.SectorId,
            movimiento.Sector,
            movimiento.TipoMovimiento,
            movimiento.CantidadMinutos,
            GetImpactoSaldo(movimiento.TipoMovimiento, movimiento.CantidadMinutos, movimiento.TipoMovimientoRelacionado),
            movimiento.FechaMovimiento,
            movimiento.Motivo,
            movimiento.Observaciones,
            movimiento.CreadoPorUsuarioId,
            movimiento.CreadoPorUsuario,
            movimiento.FechaCreacion,
            movimiento.Anulado,
            movimiento.AnuladoPorUsuarioId,
            movimiento.AnuladoPorUsuario,
            movimiento.FechaAnulacion,
            movimiento.MotivoAnulacion,
            movimiento.SolicitudHoraExtraId,
            movimiento.SolicitudUsoHorasCompensatoriasId,
            movimiento.MovimientoRelacionadoId);
    }

    private static int GetImpactoSaldo(TipoMovimientoBancoHoras tipoMovimiento, int cantidadMinutos, TipoMovimientoBancoHoras? tipoMovimientoRelacionado)
    {
        return tipoMovimiento switch
        {
            TipoMovimientoBancoHoras.Credito or TipoMovimientoBancoHoras.AjustePositivo => cantidadMinutos,
            TipoMovimientoBancoHoras.Debito or TipoMovimientoBancoHoras.AjusteNegativo => -cantidadMinutos,
            TipoMovimientoBancoHoras.Reversion when tipoMovimientoRelacionado is TipoMovimientoBancoHoras.Credito or TipoMovimientoBancoHoras.AjustePositivo => -cantidadMinutos,
            TipoMovimientoBancoHoras.Reversion when tipoMovimientoRelacionado is TipoMovimientoBancoHoras.Debito or TipoMovimientoBancoHoras.AjusteNegativo => cantidadMinutos,
            _ => 0
        };
    }

    private static string FormatMinutes(int totalMinutes)
    {
        var sign = totalMinutes < 0 ? "-" : string.Empty;
        var absolute = Math.Abs(totalMinutes);
        return $"{sign}{absolute / 60}h {absolute % 60}m";
    }

    private sealed record EmpleadoSaldoProjection(int Id, string Empleado, string Legajo, int SectorId, string Sector);

    private sealed record MovimientoSaldoProjection(
        TipoMovimientoBancoHoras TipoMovimiento,
        int CantidadMinutos,
        TipoMovimientoBancoHoras? TipoMovimientoRelacionado);

    private sealed record MovimientoEmpleadoSaldoProjection(
        int EmpleadoId,
        TipoMovimientoBancoHoras TipoMovimiento,
        int CantidadMinutos,
        TipoMovimientoBancoHoras? TipoMovimientoRelacionado);

    private sealed record MovimientoBancoHorasProjection(
        int Id,
        int EmpleadoId,
        string Empleado,
        string Legajo,
        int SectorId,
        string Sector,
        TipoMovimientoBancoHoras TipoMovimiento,
        int CantidadMinutos,
        TipoMovimientoBancoHoras? TipoMovimientoRelacionado,
        DateTime FechaMovimiento,
        string Motivo,
        string? Observaciones,
        int CreadoPorUsuarioId,
        string CreadoPorUsuario,
        DateTime FechaCreacion,
        bool Anulado,
        int? AnuladoPorUsuarioId,
        string? AnuladoPorUsuario,
        DateTime? FechaAnulacion,
        string? MotivoAnulacion,
        int? SolicitudHoraExtraId,
        int? SolicitudUsoHorasCompensatoriasId,
        int? MovimientoRelacionadoId);
}
