using Application.Common.Contracts;
using Application.Common.Exceptions;
using Application.Notificaciones;
using Domain.Entities;
using Domain.Enums;

namespace Application.BancoHoras;

internal sealed class BancoHorasService : IBancoHorasService
{
    private readonly IBancoHorasCommands _commands;
    private readonly INotificacionCommands _notificacionCommands;
    private readonly IBancoHorasQueries _queries;
    private readonly IUsuarioQueries _usuarioQueries;

    public BancoHorasService(
        IBancoHorasQueries queries,
        IBancoHorasCommands commands,
        IUsuarioQueries usuarioQueries,
        INotificacionCommands notificacionCommands)
    {
        _queries = queries;
        _commands = commands;
        _usuarioQueries = usuarioQueries;
        _notificacionCommands = notificacionCommands;
    }

    public async Task<BancoHorasSaldoDto> GetMySaldoAsync(BancoHorasActor actor, CancellationToken cancellationToken)
    {
        return await _queries.GetSaldoByEmpleadoAsync(actor.UsuarioId, cancellationToken)
            ?? throw new NotFoundException("Empleado no encontrado.");
    }

    public async Task<IReadOnlyCollection<BancoHorasMovimientoListItemDto>> ListMyMovimientosAsync(BancoHorasMovimientoFilter filter, BancoHorasActor actor, CancellationToken cancellationToken)
    {
        return await _queries.ListMovimientosAsync(actor.UsuarioId, filter, cancellationToken);
    }

    public async Task<BancoHorasSaldoDto> GetSaldoEmpleadoAsync(BancoHorasEmpleadoSaldoFilter filter, BancoHorasActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);

        if (!filter.EmpleadoId.HasValue && string.IsNullOrWhiteSpace(filter.Legajo))
        {
            throw new ApplicationValidationException("Debe indicar empleadoId o legajo.");
        }

        return await _queries.GetSaldoByEmpleadoOrLegajoAsync(filter.EmpleadoId, filter.Legajo, cancellationToken)
            ?? throw new NotFoundException("Empleado no encontrado.");
    }

    public async Task<IReadOnlyCollection<BancoHorasSaldoDto>> ListSaldosAsync(BancoHorasSaldoFilter filter, BancoHorasActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        return await _queries.ListSaldosAsync(filter, cancellationToken);
    }

    public async Task<BancoHorasMovimientoDetailsDto> RegistrarAjustePositivoAsync(RegistrarAjusteBancoHorasRequest request, BancoHorasActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        await EnsureActiveEmployeeAsync(request.EmpleadoId, cancellationToken);
        ValidatePositiveMinutes(request.CantidadMinutos);
        ValidateReason(request.Motivo, "Debe indicar el motivo del ajuste positivo.");

        var movimiento = CreateMovimiento(
            request.EmpleadoId,
            TipoMovimientoBancoHoras.AjustePositivo,
            request.CantidadMinutos,
            request.Motivo,
            request.Observaciones,
            actor.UsuarioId,
            null,
            null,
            null);

        await _commands.AddAsync(movimiento, cancellationToken);
        await NotifyMovimientoCreadoAsync(movimiento, "Se registro un ajuste positivo en tu banco de horas.", movimiento.FechaCreacion, cancellationToken);
        return await GetMovimientoOrThrowAsync(movimiento.Id, cancellationToken);
    }

    public async Task<BancoHorasMovimientoDetailsDto> RegistrarAjusteNegativoAsync(RegistrarAjusteBancoHorasRequest request, BancoHorasActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        await EnsureActiveEmployeeAsync(request.EmpleadoId, cancellationToken);
        ValidatePositiveMinutes(request.CantidadMinutos);
        ValidateReason(request.Motivo, "Debe indicar el motivo del ajuste negativo.");
        await EnsureDebitAllowedAsync(request.EmpleadoId, request.CantidadMinutos, request.PermitirSaldoNegativo, actor, cancellationToken);

        var movimiento = CreateMovimiento(
            request.EmpleadoId,
            TipoMovimientoBancoHoras.AjusteNegativo,
            request.CantidadMinutos,
            request.Motivo,
            request.Observaciones,
            actor.UsuarioId,
            null,
            null,
            null);

        await _commands.AddAsync(movimiento, cancellationToken);
        await NotifyMovimientoCreadoAsync(movimiento, "Se registro un ajuste negativo en tu banco de horas.", movimiento.FechaCreacion, cancellationToken);
        return await GetMovimientoOrThrowAsync(movimiento.Id, cancellationToken);
    }

    public async Task<BancoHorasMovimientoDetailsDto> RegistrarSaldoInicialAsync(RegistrarSaldoInicialBancoHorasRequest request, BancoHorasActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        await EnsureActiveEmployeeAsync(request.EmpleadoId, cancellationToken);

        if (request.CantidadMinutos == 0)
        {
            throw new ApplicationValidationException("El saldo inicial debe ser distinto de cero.");
        }

        ValidateReason(request.Motivo, "Debe indicar el motivo del saldo inicial.");

        var tipoMovimiento = request.CantidadMinutos > 0
            ? TipoMovimientoBancoHoras.AjustePositivo
            : TipoMovimientoBancoHoras.AjusteNegativo;
        var cantidadMinutos = Math.Abs(request.CantidadMinutos);

        if (tipoMovimiento == TipoMovimientoBancoHoras.AjusteNegativo)
        {
            await EnsureDebitAllowedAsync(request.EmpleadoId, cantidadMinutos, request.PermitirSaldoNegativo, actor, cancellationToken);
        }

        var movimiento = CreateMovimiento(
            request.EmpleadoId,
            tipoMovimiento,
            cantidadMinutos,
            request.Motivo,
            request.Observaciones,
            actor.UsuarioId,
            null,
            null,
            null);

        await _commands.AddAsync(movimiento, cancellationToken);
        await NotifyMovimientoCreadoAsync(movimiento, "Se registro un saldo inicial en tu banco de horas.", movimiento.FechaCreacion, cancellationToken);
        return await GetMovimientoOrThrowAsync(movimiento.Id, cancellationToken);
    }

    public async Task AnularMovimientoAsync(int id, AnularMovimientoBancoHorasRequest request, BancoHorasActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        ValidateReason(request.Motivo, "Debe indicar el motivo de anulacion.");

        var movimiento = await _queries.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Movimiento de banco de horas no encontrado.");

        if (movimiento.Anulado)
        {
            throw new BusinessRuleException("El movimiento ya se encuentra anulado.");
        }

        if (movimiento.TipoMovimiento == TipoMovimientoBancoHoras.Reversion)
        {
            throw new BusinessRuleException("Una reversion no puede anularse desde esta operacion.");
        }

        var utcNow = DateTime.UtcNow;
        movimiento.Anulado = true;
        movimiento.AnuladoPorUsuarioId = actor.UsuarioId;
        movimiento.FechaAnulacion = utcNow;
        movimiento.MotivoAnulacion = request.Motivo.Trim();

        await _commands.UpdateAsync(movimiento, cancellationToken);
        await NotifyMovimientoAnuladoAsync(movimiento, utcNow, cancellationToken);
    }

    public async Task<BancoHorasMovimientoDetailsDto> GetMovimientoAsync(int id, BancoHorasActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        return await GetMovimientoOrThrowAsync(id, cancellationToken);
    }

    private Task NotifyMovimientoCreadoAsync(MovimientoBancoHoras movimiento, string mensaje, DateTime utcNow, CancellationToken cancellationToken)
    {
        return NotifyAsync(
            [movimiento.EmpleadoId],
            TipoNotificacion.MovimientoBancoHorasCreado,
            "Movimiento de banco de horas creado",
            mensaje,
            nameof(MovimientoBancoHoras),
            movimiento.Id,
            utcNow,
            cancellationToken);
    }

    private Task NotifyMovimientoAnuladoAsync(MovimientoBancoHoras movimiento, DateTime utcNow, CancellationToken cancellationToken)
    {
        return NotifyAsync(
            [movimiento.EmpleadoId],
            TipoNotificacion.MovimientoBancoHorasAnulado,
            "Movimiento de banco de horas anulado",
            "Se anulo un movimiento en tu banco de horas.",
            nameof(MovimientoBancoHoras),
            movimiento.Id,
            utcNow,
            cancellationToken);
    }

    private Task NotifyAsync(
        IEnumerable<int> usuarioDestinatarioIds,
        TipoNotificacion tipo,
        string titulo,
        string mensaje,
        string? entidadRelacionada,
        int? entidadRelacionadaId,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        var notificaciones = NotificacionFactory.CreateMany(
            usuarioDestinatarioIds,
            tipo,
            titulo,
            mensaje,
            entidadRelacionada,
            entidadRelacionadaId,
            utcNow);

        return _notificacionCommands.AddRangeAsync(notificaciones, cancellationToken);
    }

    private async Task EnsureActiveEmployeeAsync(int empleadoId, CancellationToken cancellationToken)
    {
        var empleado = await _usuarioQueries.GetByIdAsync(empleadoId, cancellationToken)
            ?? throw new NotFoundException("Empleado no encontrado.");

        if (!empleado.Activo || empleado.EliminadoLogicamente)
        {
            throw new BusinessRuleException("No se puede operar sobre un empleado inactivo.");
        }

        if (!empleado.SectorId.HasValue)
        {
            throw new BusinessRuleException("No se puede operar sobre un usuario sin sector asignado.");
        }
    }

    private async Task EnsureDebitAllowedAsync(int empleadoId, int cantidadMinutos, bool permitirSaldoNegativo, BancoHorasActor actor, CancellationToken cancellationToken)
    {
        var saldo = await _queries.GetSaldoMinutosAsync(empleadoId, cancellationToken);
        if (cantidadMinutos <= saldo)
        {
            return;
        }

        if (!permitirSaldoNegativo)
        {
            throw new BusinessRuleException("No se puede descontar una cantidad mayor al saldo disponible.");
        }

        if (!actor.EsAdministrador)
        {
            throw new UnauthorizedAccessException("Solo un administrador puede autorizar saldo negativo.");
        }
    }

    private async Task<BancoHorasMovimientoDetailsDto> GetMovimientoOrThrowAsync(int id, CancellationToken cancellationToken)
    {
        return await _queries.GetDetailsAsync(id, cancellationToken)
            ?? throw new NotFoundException("Movimiento de banco de horas no encontrado.");
    }

    private static MovimientoBancoHoras CreateMovimiento(
        int empleadoId,
        TipoMovimientoBancoHoras tipoMovimiento,
        int cantidadMinutos,
        string motivo,
        string? observaciones,
        int creadoPorUsuarioId,
        int? solicitudHoraExtraId,
        int? solicitudUsoHorasCompensatoriasId,
        int? movimientoRelacionadoId)
    {
        var utcNow = DateTime.UtcNow;
        return new MovimientoBancoHoras
        {
            EmpleadoId = empleadoId,
            SolicitudHoraExtraId = solicitudHoraExtraId,
            SolicitudUsoHorasCompensatoriasId = solicitudUsoHorasCompensatoriasId,
            TipoMovimiento = tipoMovimiento,
            CantidadMinutos = cantidadMinutos,
            FechaMovimiento = utcNow,
            Motivo = motivo.Trim(),
            Observaciones = NormalizeOptional(observaciones),
            CreadoPorUsuarioId = creadoPorUsuarioId,
            FechaCreacion = utcNow,
            Anulado = false,
            MovimientoRelacionadoId = movimientoRelacionadoId
        };
    }

    private static void EnsureRrhhOrAdmin(BancoHorasActor actor)
    {
        if (!actor.EsRecursosHumanos && !actor.EsAdministrador)
        {
            throw new UnauthorizedAccessException("Se requiere rol RecursosHumanos o Administrador.");
        }
    }

    private static void ValidatePositiveMinutes(int cantidadMinutos)
    {
        if (cantidadMinutos <= 0)
        {
            throw new ApplicationValidationException("La cantidad de minutos debe ser mayor a cero.");
        }
    }

    private static void ValidateReason(string? reason, string message)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ApplicationValidationException(message);
        }
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
