using System.Text.Json;
using Application.Auditoria;
using Application.Common.Contracts;
using Application.Common.Exceptions;
using Application.Notificaciones;
using Domain.Entities;
using Domain.Enums;

namespace Application.SolicitudesUsoHorasCompensatorias;

internal sealed class SolicitudUsoHorasCompensatoriasService : ISolicitudUsoHorasCompensatoriasService
{
    private const string AuditResultSuccess = "Exitoso";
    private const string AuditActionCreateSolicitudUso = "Crear solicitud de uso de horas";
    private const string AuditActionApproveSolicitudUso = "Aprobar solicitud de uso de horas";
    private const string AuditActionRejectSolicitudUso = "Rechazar solicitud de uso de horas";
    private const string AuditActionCancelSolicitudUso = "Cancelar solicitud de uso de horas";
    private const string AuditActionMarkSolicitudUsoAsUsed = "Marcar solicitud de uso de horas como utilizada";
    private const string AuditActionCreateDebitoBancoHoras = "Crear debito de banco de horas";
    private const string AuditActionCreateReversionBancoHoras = "Crear reversion de banco de horas";
    private const string AuditRoleEmpleado = "Empleado";
    private const string AuditRoleJefe = "Jefe";
    private const string AuditRoleRecursosHumanos = "RecursosHumanos";
    private const string AuditRoleAdministrador = "Administrador";
    private static readonly JsonSerializerOptions AuditJsonOptions = new();

    private readonly IAuditoriaService _auditoria;
    private readonly IBancoHorasQueries _bancoHorasQueries;
    private readonly ISolicitudUsoHorasCompensatoriasCommands _commands;
    private readonly INotificacionCommands _notificacionCommands;
    private readonly ISolicitudUsoHorasCompensatoriasQueries _queries;
    private readonly IUsuarioQueries _usuarioQueries;

    public SolicitudUsoHorasCompensatoriasService(
        ISolicitudUsoHorasCompensatoriasQueries queries,
        ISolicitudUsoHorasCompensatoriasCommands commands,
        IBancoHorasQueries bancoHorasQueries,
        IUsuarioQueries usuarioQueries,
        INotificacionCommands notificacionCommands,
        IAuditoriaService auditoria)
    {
        _queries = queries;
        _commands = commands;
        _bancoHorasQueries = bancoHorasQueries;
        _usuarioQueries = usuarioQueries;
        _notificacionCommands = notificacionCommands;
        _auditoria = auditoria;
    }

    public Task<SolicitudUsoHorasCompensatoriasDetailsDto> CreateOwnAsync(CreateSolicitudUsoHorasCompensatoriasRequest request, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken)
    {
        return CreateInternalAsync(
            actor.UsuarioId,
            request.Fecha,
            request.HoraDesde,
            request.HoraHasta,
            request.Motivo,
            request.ObservacionesEmpleado,
            actor,
            AuditRoleEmpleado,
            cancellationToken);
    }

    public Task<SolicitudUsoHorasCompensatoriasDetailsDto> CreateForEmployeeAsync(CreateSolicitudUsoHorasCompensatoriasAdminRequest request, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        return CreateInternalAsync(
            request.EmpleadoId,
            request.Fecha,
            request.HoraDesde,
            request.HoraHasta,
            request.Motivo,
            request.ObservacionesEmpleado,
            actor,
            GetManagementAuditRole(actor),
            cancellationToken);
    }

    public async Task<IReadOnlyCollection<SolicitudUsoHorasCompensatoriasListItemDto>> ListMineAsync(SolicitudUsoHorasCompensatoriasEmpleadoFilter filter, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken)
    {
        return await _queries.ListMineAsync(actor.UsuarioId, filter, cancellationToken);
    }

    public async Task<SolicitudUsoHorasCompensatoriasDetailsDto> GetMineByIdAsync(int id, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken)
    {
        var solicitud = await GetDetailsOrThrowAsync(id, cancellationToken);
        if (solicitud.EmpleadoId != actor.UsuarioId)
        {
            throw new UnauthorizedAccessException("No puede consultar una solicitud de otro empleado.");
        }

        return solicitud;
    }

    public async Task CancelMineAsync(int id, CancelSolicitudUsoHorasCompensatoriasRequest request, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken)
    {
        var solicitud = await GetEntityOrThrowAsync(id, cancellationToken);
        if (solicitud.EmpleadoId != actor.UsuarioId)
        {
            throw new UnauthorizedAccessException("No puede cancelar una solicitud de otro empleado.");
        }

        if (solicitud.Estado != EstadoSolicitudUsoHorasCompensatorias.Pendiente)
        {
            throw new BusinessRuleException("El empleado solo puede cancelar solicitudes pendientes.");
        }

        var previous = solicitud.Estado;
        var previousAuditData = CreateSolicitudAuditSnapshot(solicitud, AuditRoleEmpleado);
        var utcNow = DateTime.UtcNow;
        solicitud.Estado = EstadoSolicitudUsoHorasCompensatorias.Cancelada;
        solicitud.FechaCancelacion = utcNow;
        solicitud.CanceladoPorUsuarioId = actor.UsuarioId;
        solicitud.MotivoCancelacion = NormalizeOptional(request.Motivo);

        await _commands.UpdateAsync(
            solicitud,
            [CreateHistory(solicitud.Id, previous, solicitud.Estado, AccionHistorialSolicitudUsoHorasCompensatorias.CanceladaPorEmpleado, actor.UsuarioId, utcNow, solicitud.MotivoCancelacion)],
            cancellationToken);

        await AuditSolicitudUsoAsync(
            AuditActionCancelSolicitudUso,
            solicitud,
            actor,
            previousAuditData,
            CreateSolicitudAuditSnapshot(solicitud, AuditRoleEmpleado),
            cancellationToken);

        await NotifySolicitudUsoCanceladaAsync(solicitud, actor.UsuarioId, utcNow, cancellationToken);
    }

    public async Task<IReadOnlyCollection<SolicitudUsoHorasCompensatoriasListItemDto>> ListPendingForBossAsync(SolicitudUsoHorasCompensatoriasJefeFilter filter, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken)
    {
        EnsureBoss(actor);
        return await _queries.ListPendingForBossAsync(actor.UsuarioId, filter, cancellationToken);
    }

    public Task ApproveAsBossAsync(int id, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken)
    {
        EnsureBoss(actor);
        return ApproveInternalAsync(id, actor, requireBossAssignment: true, allowOwnRequest: false, cancellationToken);
    }

    public Task RejectAsBossAsync(int id, RechazarSolicitudUsoHorasCompensatoriasRequest request, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken)
    {
        EnsureBoss(actor);
        return RejectInternalAsync(id, request.Motivo, actor, requireBossAssignment: true, allowOwnRequest: false, cancellationToken);
    }

    public async Task MarkAsUsedAsync(int id, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken)
    {
        EnsureBoss(actor);
        var solicitud = await GetEntityOrThrowAsync(id, cancellationToken);
        await EnsureBossCanActOnEmployeeAsync(actor.UsuarioId, solicitud.EmpleadoId, cancellationToken);

        if (solicitud.Estado != EstadoSolicitudUsoHorasCompensatorias.Aprobada)
        {
            throw new BusinessRuleException("Solo una solicitud aprobada puede marcarse como utilizada.");
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (solicitud.Fecha > today)
        {
            throw new BusinessRuleException("La solicitud solo puede marcarse como utilizada desde la fecha solicitada.");
        }

        var previous = solicitud.Estado;
        var previousAuditData = CreateSolicitudAuditSnapshot(solicitud, AuditRoleJefe);
        var utcNow = DateTime.UtcNow;
        solicitud.Estado = EstadoSolicitudUsoHorasCompensatorias.Utilizada;

        await _commands.UpdateAsync(
            solicitud,
            [CreateHistory(solicitud.Id, previous, solicitud.Estado, AccionHistorialSolicitudUsoHorasCompensatorias.MarcadaComoUtilizada, actor.UsuarioId, utcNow, "Solicitud marcada como utilizada.")],
            cancellationToken);

        await AuditSolicitudUsoAsync(
            AuditActionMarkSolicitudUsoAsUsed,
            solicitud,
            actor,
            previousAuditData,
            CreateSolicitudAuditSnapshot(solicitud, AuditRoleJefe),
            cancellationToken);
    }

    public async Task<IReadOnlyCollection<SolicitudUsoHorasCompensatoriasListItemDto>> ListAllAsync(SolicitudUsoHorasCompensatoriasAdminFilter filter, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        return await _queries.ListAllAsync(filter, cancellationToken);
    }

    public async Task<SolicitudUsoHorasCompensatoriasDetailsDto> GetByIdForManagementAsync(int id, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        return await GetDetailsOrThrowAsync(id, cancellationToken);
    }

    public Task ApproveAsManagementAsync(int id, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        return ApproveInternalAsync(id, actor, requireBossAssignment: false, allowOwnRequest: actor.EsAdministrador || actor.EsRecursosHumanos, cancellationToken);
    }

    public Task RejectAsManagementAsync(int id, RechazarSolicitudUsoHorasCompensatoriasRequest request, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        return RejectInternalAsync(id, request.Motivo, actor, requireBossAssignment: false, allowOwnRequest: actor.EsAdministrador || actor.EsRecursosHumanos, cancellationToken);
    }

    public async Task CancelAsManagementAsync(int id, CancelSolicitudUsoHorasCompensatoriasRequest request, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        ValidateReason(request.Motivo, "Debe indicar el motivo de cancelacion.");

        var solicitud = await GetEntityOrThrowAsync(id, cancellationToken);
        if (solicitud.Estado is EstadoSolicitudUsoHorasCompensatorias.Rechazada or EstadoSolicitudUsoHorasCompensatorias.Cancelada or EstadoSolicitudUsoHorasCompensatorias.Utilizada)
        {
            throw new BusinessRuleException("Solo puede cancelar solicitudes pendientes o aprobadas.");
        }

        var auditRole = GetManagementAuditRole(actor);
        var previous = solicitud.Estado;
        var previousAuditData = CreateSolicitudAuditSnapshot(solicitud, auditRole);
        var utcNow = DateTime.UtcNow;
        solicitud.Estado = EstadoSolicitudUsoHorasCompensatorias.Cancelada;
        solicitud.FechaCancelacion = utcNow;
        solicitud.CanceladoPorUsuarioId = actor.UsuarioId;
        solicitud.MotivoCancelacion = request.Motivo!.Trim();

        var action = actor.EsAdministrador
            ? AccionHistorialSolicitudUsoHorasCompensatorias.CanceladaPorAdministrador
            : AccionHistorialSolicitudUsoHorasCompensatorias.CanceladaPorRecursosHumanos;

        var historial = new List<HistorialSolicitudUsoHorasCompensatorias>
        {
            CreateHistory(solicitud.Id, previous, solicitud.Estado, action, actor.UsuarioId, utcNow, solicitud.MotivoCancelacion)
        };

        if (previous == EstadoSolicitudUsoHorasCompensatorias.Aprobada)
        {
            var debito = await _bancoHorasQueries.GetActiveDebitoBySolicitudUsoAsync(solicitud.Id, cancellationToken)
                ?? throw new BusinessRuleException("No se encontro el debito asociado a la solicitud aprobada.");

            if (await _bancoHorasQueries.ExistsReversionForMovimientoAsync(debito.Id, cancellationToken))
            {
                throw new ConflictException("El debito asociado ya tiene una reversion registrada.");
            }

            var reversion = CreateMovimientoBancoHoras(
                solicitud.EmpleadoId,
                TipoMovimientoBancoHoras.Reversion,
                debito.CantidadMinutos,
                "Reversion por cancelacion de uso de horas compensatorias.",
                solicitud.MotivoCancelacion,
                actor.UsuarioId,
                null,
                solicitud.Id,
                debito.Id);

            historial.Add(CreateHistory(solicitud.Id, previous, solicitud.Estado, AccionHistorialSolicitudUsoHorasCompensatorias.ReversionGenerada, actor.UsuarioId, utcNow, "Reversion del debito generada."));
            await _commands.UpdateWithReversionAsync(solicitud, historial, reversion, cancellationToken);
            await AuditSolicitudUsoAsync(
                AuditActionCancelSolicitudUso,
                solicitud,
                actor,
                previousAuditData,
                CreateSolicitudAuditSnapshot(solicitud, auditRole),
                cancellationToken);
            await AuditMovimientoBancoHorasAsync(
                AuditActionCreateReversionBancoHoras,
                reversion,
                actor,
                auditRole,
                cancellationToken);
            await NotifySolicitudUsoCanceladaAsync(solicitud, actor.UsuarioId, utcNow, cancellationToken);
            await NotifyMovimientoBancoHorasCreadoAsync(reversion, "Se genero una reversion en tu banco de horas por una solicitud cancelada.", utcNow, cancellationToken);
            return;
        }

        await _commands.UpdateAsync(solicitud, historial, cancellationToken);
        await AuditSolicitudUsoAsync(
            AuditActionCancelSolicitudUso,
            solicitud,
            actor,
            previousAuditData,
            CreateSolicitudAuditSnapshot(solicitud, auditRole),
            cancellationToken);
        await NotifySolicitudUsoCanceladaAsync(solicitud, actor.UsuarioId, utcNow, cancellationToken);
    }

    public async Task<BancoMovimientoUsoHorasCompensatoriasDto> GetMovimientoAsync(int id, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        var solicitud = await GetDetailsOrThrowAsync(id, cancellationToken);
        return solicitud.MovimientoBancoHoras
            ?? throw new NotFoundException("La solicitud no tiene movimiento de banco asociado.");
    }

    private async Task<SolicitudUsoHorasCompensatoriasDetailsDto> CreateInternalAsync(
        int empleadoId,
        DateOnly fecha,
        TimeOnly horaDesde,
        TimeOnly horaHasta,
        string motivo,
        string? observacionesEmpleado,
        SolicitudUsoHorasCompensatoriasActor actor,
        string auditRole,
        CancellationToken cancellationToken)
    {
        ValidateSolicitudInput(fecha, horaDesde, horaHasta, motivo);

        if (empleadoId != actor.UsuarioId && !actor.EsAdministrador && !actor.EsRecursosHumanos)
        {
            throw new UnauthorizedAccessException("Solo Recursos Humanos o un administrador puede crear solicitudes para otro empleado.");
        }

        var empleado = await _usuarioQueries.GetByIdAsync(empleadoId, cancellationToken)
            ?? throw new NotFoundException("Empleado no encontrado.");

        if (!empleado.Activo || empleado.EliminadoLogicamente)
        {
            throw new BusinessRuleException("No se puede crear una solicitud para un empleado inactivo.");
        }

        if (!empleado.SectorId.HasValue)
        {
            throw new BusinessRuleException("No se puede crear una solicitud para un usuario sin sector asignado.");
        }

        var utcNow = DateTime.UtcNow;
        var solicitud = new SolicitudUsoHorasCompensatorias
        {
            EmpleadoId = empleadoId,
            SectorId = empleado.SectorId.Value,
            Fecha = fecha,
            HoraDesde = horaDesde,
            HoraHasta = horaHasta,
            CantidadMinutos = CalculateMinutes(fecha, horaDesde, horaHasta),
            Motivo = motivo.Trim(),
            ObservacionesEmpleado = NormalizeOptional(observacionesEmpleado),
            Estado = EstadoSolicitudUsoHorasCompensatorias.Pendiente,
            FechaSolicitud = utcNow
        };

        var historial = new HistorialSolicitudUsoHorasCompensatorias
        {
            SolicitudUsoHorasCompensatorias = solicitud,
            EstadoAnterior = null,
            EstadoNuevo = solicitud.Estado,
            Accion = AccionHistorialSolicitudUsoHorasCompensatorias.Creada,
            RealizadoPorUsuarioId = actor.UsuarioId,
            FechaHora = utcNow,
            Comentario = "Solicitud creada."
        };

        await _commands.AddAsync(solicitud, historial, cancellationToken);
        await AuditSolicitudUsoAsync(
            AuditActionCreateSolicitudUso,
            solicitud,
            actor,
            null,
            CreateSolicitudAuditSnapshot(solicitud, auditRole),
            cancellationToken);
        await NotifySolicitudUsoCreadaAsync(solicitud, utcNow, cancellationToken);
        return await GetDetailsOrThrowAsync(solicitud.Id, cancellationToken);
    }

    private async Task ApproveInternalAsync(int id, SolicitudUsoHorasCompensatoriasActor actor, bool requireBossAssignment, bool allowOwnRequest, CancellationToken cancellationToken)
    {
        var solicitud = await GetEntityOrThrowAsync(id, cancellationToken);

        if (!allowOwnRequest && solicitud.EmpleadoId == actor.UsuarioId)
        {
            throw new BusinessRuleException("Nadie puede aprobar su propia solicitud.");
        }

        if (requireBossAssignment)
        {
            await EnsureBossCanActOnEmployeeAsync(actor.UsuarioId, solicitud.EmpleadoId, cancellationToken);
        }

        if (solicitud.Estado != EstadoSolicitudUsoHorasCompensatorias.Pendiente)
        {
            throw new BusinessRuleException("La solicitud no esta pendiente de aprobacion.");
        }

        // var saldo = await _bancoHorasQueries.GetSaldoMinutosAsync(solicitud.EmpleadoId, cancellationToken);
        // if (solicitud.CantidadMinutos > saldo)
        // {
        //     throw new BusinessRuleException("El empleado no tiene saldo suficiente para aprobar el uso solicitado.");
        // }

        if (await _bancoHorasQueries.ExistsActiveDebitoForSolicitudUsoAsync(solicitud.Id, cancellationToken))
        {
            throw new ConflictException("La solicitud ya tiene un debito activo en el banco de horas.");
        }

        var auditRole = requireBossAssignment ? AuditRoleJefe : GetManagementAuditRole(actor);
        var previous = solicitud.Estado;
        var previousAuditData = CreateSolicitudAuditSnapshot(solicitud, auditRole);
        var utcNow = DateTime.UtcNow;
        solicitud.Estado = EstadoSolicitudUsoHorasCompensatorias.Aprobada;
        solicitud.FechaResolucion = utcNow;
        solicitud.ResueltoPorUsuarioId = actor.UsuarioId;
        if (actor.EsJefeSector && !solicitud.JefeResponsableId.HasValue)
        {
            solicitud.JefeResponsableId = actor.UsuarioId;
        }

        var movimiento = CreateMovimientoBancoHoras(
            solicitud.EmpleadoId,
            TipoMovimientoBancoHoras.Debito,
            solicitud.CantidadMinutos,
            "Debito por uso aprobado de horas compensatorias.",
            solicitud.Motivo,
            actor.UsuarioId,
            null,
            solicitud.Id,
            null);

        var historial = new List<HistorialSolicitudUsoHorasCompensatorias>
        {
            CreateHistory(solicitud.Id, previous, solicitud.Estado, AccionHistorialSolicitudUsoHorasCompensatorias.Aprobada, actor.UsuarioId, utcNow, "Solicitud aprobada."),
            CreateHistory(solicitud.Id, solicitud.Estado, solicitud.Estado, AccionHistorialSolicitudUsoHorasCompensatorias.DebitoGenerado, actor.UsuarioId, utcNow, "Debito generado en banco de horas.")
        };

        await _commands.UpdateWithMovimientoAsync(solicitud, historial, movimiento, cancellationToken);
        solicitud.MovimientoBancoHorasId = movimiento.Id;
        await AuditSolicitudUsoAsync(
            AuditActionApproveSolicitudUso,
            solicitud,
            actor,
            previousAuditData,
            CreateSolicitudAuditSnapshot(solicitud, auditRole),
            cancellationToken);
        await AuditMovimientoBancoHorasAsync(
            AuditActionCreateDebitoBancoHoras,
            movimiento,
            actor,
            auditRole,
            cancellationToken);
        await NotifySolicitudUsoAprobadaAsync(solicitud, utcNow, cancellationToken);
        await NotifyMovimientoBancoHorasCreadoAsync(movimiento, "Se genero un debito en tu banco de horas por una solicitud de uso aprobada.", utcNow, cancellationToken);
    }

    private async Task RejectInternalAsync(int id, string? motivo, SolicitudUsoHorasCompensatoriasActor actor, bool requireBossAssignment, bool allowOwnRequest, CancellationToken cancellationToken)
    {
        ValidateReason(motivo, "Debe indicar el motivo de rechazo.");

        var solicitud = await GetEntityOrThrowAsync(id, cancellationToken);

        if (!allowOwnRequest && solicitud.EmpleadoId == actor.UsuarioId)
        {
            throw new BusinessRuleException("Nadie puede rechazar su propia solicitud.");
        }

        if (requireBossAssignment)
        {
            await EnsureBossCanActOnEmployeeAsync(actor.UsuarioId, solicitud.EmpleadoId, cancellationToken);
        }

        if (solicitud.Estado != EstadoSolicitudUsoHorasCompensatorias.Pendiente)
        {
            throw new BusinessRuleException("La solicitud no esta pendiente de resolucion.");
        }

        var auditRole = requireBossAssignment ? AuditRoleJefe : GetManagementAuditRole(actor);
        var previous = solicitud.Estado;
        var previousAuditData = CreateSolicitudAuditSnapshot(solicitud, auditRole);
        var utcNow = DateTime.UtcNow;
        solicitud.Estado = EstadoSolicitudUsoHorasCompensatorias.Rechazada;
        solicitud.FechaResolucion = utcNow;
        solicitud.ResueltoPorUsuarioId = actor.UsuarioId;
        solicitud.MotivoRechazo = motivo!.Trim();
        if (actor.EsJefeSector && !solicitud.JefeResponsableId.HasValue)
        {
            solicitud.JefeResponsableId = actor.UsuarioId;
        }

        await _commands.UpdateAsync(
            solicitud,
            [CreateHistory(solicitud.Id, previous, solicitud.Estado, AccionHistorialSolicitudUsoHorasCompensatorias.Rechazada, actor.UsuarioId, utcNow, solicitud.MotivoRechazo)],
            cancellationToken);

        await AuditSolicitudUsoAsync(
            AuditActionRejectSolicitudUso,
            solicitud,
            actor,
            previousAuditData,
            CreateSolicitudAuditSnapshot(solicitud, auditRole),
            cancellationToken);

        await NotifySolicitudUsoRechazadaAsync(solicitud, utcNow, cancellationToken);
    }

    private Task AuditSolicitudUsoAsync(
        string accion,
        SolicitudUsoHorasCompensatorias solicitud,
        SolicitudUsoHorasCompensatoriasActor actor,
        object? datosAnteriores,
        object? datosNuevos,
        CancellationToken cancellationToken)
    {
        return _auditoria.RegistrarAsync(
            new RegistrarAuditoriaRequest(
                actor.UsuarioId,
                accion,
                nameof(SolicitudUsoHorasCompensatorias),
                solicitud.Id,
                SerializeAuditData(datosAnteriores),
                SerializeAuditData(datosNuevos),
                actor.DireccionIp,
                actor.UserAgent,
                AuditResultSuccess,
                null),
            cancellationToken);
    }

    private Task AuditMovimientoBancoHorasAsync(
        string accion,
        MovimientoBancoHoras movimiento,
        SolicitudUsoHorasCompensatoriasActor actor,
        string auditRole,
        CancellationToken cancellationToken)
    {
        return _auditoria.RegistrarAsync(
            new RegistrarAuditoriaRequest(
                actor.UsuarioId,
                accion,
                nameof(MovimientoBancoHoras),
                movimiento.Id,
                null,
                SerializeAuditData(CreateMovimientoBancoHorasAuditSnapshot(movimiento, auditRole)),
                actor.DireccionIp,
                actor.UserAgent,
                AuditResultSuccess,
                null),
            cancellationToken);
    }

    private static object CreateSolicitudAuditSnapshot(SolicitudUsoHorasCompensatorias solicitud, string auditRole)
    {
        return new
        {
            solicitud.EmpleadoId,
            solicitud.SectorId,
            solicitud.JefeResponsableId,
            solicitud.Fecha,
            solicitud.HoraDesde,
            solicitud.HoraHasta,
            solicitud.CantidadMinutos,
            Estado = solicitud.Estado.ToString(),
            solicitud.FechaSolicitud,
            solicitud.FechaResolucion,
            solicitud.ResueltoPorUsuarioId,
            MotivoRechazoRegistrado = !string.IsNullOrWhiteSpace(solicitud.MotivoRechazo),
            solicitud.FechaCancelacion,
            solicitud.CanceladoPorUsuarioId,
            MotivoCancelacionRegistrado = !string.IsNullOrWhiteSpace(solicitud.MotivoCancelacion),
            solicitud.MovimientoBancoHorasId,
            RolOperacion = auditRole
        };
    }

    private static object CreateMovimientoBancoHorasAuditSnapshot(MovimientoBancoHoras movimiento, string auditRole)
    {
        return new
        {
            movimiento.EmpleadoId,
            movimiento.SolicitudHoraExtraId,
            movimiento.SolicitudUsoHorasCompensatoriasId,
            TipoMovimiento = movimiento.TipoMovimiento.ToString(),
            movimiento.CantidadMinutos,
            movimiento.FechaMovimiento,
            MotivoRegistrado = !string.IsNullOrWhiteSpace(movimiento.Motivo),
            ObservacionesRegistradas = !string.IsNullOrWhiteSpace(movimiento.Observaciones),
            movimiento.CreadoPorUsuarioId,
            movimiento.FechaCreacion,
            movimiento.Anulado,
            movimiento.MovimientoRelacionadoId,
            RolOperacion = auditRole
        };
    }

    private static string? SerializeAuditData(object? data)
    {
        return data is null ? null : JsonSerializer.Serialize(data, AuditJsonOptions);
    }

    private static string GetManagementAuditRole(SolicitudUsoHorasCompensatoriasActor actor)
    {
        return actor.EsAdministrador ? AuditRoleAdministrador : AuditRoleRecursosHumanos;
    }

    private async Task NotifySolicitudUsoCreadaAsync(SolicitudUsoHorasCompensatorias solicitud, DateTime utcNow, CancellationToken cancellationToken)
    {
        var jefes = await _usuarioQueries.GetActiveBossesByEmployeeAsync(solicitud.EmpleadoId, cancellationToken);
        await NotifyAsync(
            jefes.Select(jefe => jefe.Id),
            TipoNotificacion.SolicitudUsoHorasCreada,
            "Solicitud de uso de horas creada",
            $"Hay una solicitud de uso de horas compensatorias pendiente para el {solicitud.Fecha:dd/MM/yyyy}.",
            nameof(SolicitudUsoHorasCompensatorias),
            solicitud.Id,
            utcNow,
            cancellationToken);
    }

    private Task NotifySolicitudUsoAprobadaAsync(SolicitudUsoHorasCompensatorias solicitud, DateTime utcNow, CancellationToken cancellationToken)
    {
        return NotifyAsync(
            [solicitud.EmpleadoId],
            TipoNotificacion.SolicitudUsoHorasAprobada,
            "Solicitud de uso de horas aprobada",
            $"Tu solicitud de uso de horas compensatorias del {solicitud.Fecha:dd/MM/yyyy} fue aprobada.",
            nameof(SolicitudUsoHorasCompensatorias),
            solicitud.Id,
            utcNow,
            cancellationToken);
    }

    private Task NotifySolicitudUsoRechazadaAsync(SolicitudUsoHorasCompensatorias solicitud, DateTime utcNow, CancellationToken cancellationToken)
    {
        return NotifyAsync(
            [solicitud.EmpleadoId],
            TipoNotificacion.SolicitudUsoHorasRechazada,
            "Solicitud de uso de horas rechazada",
            $"Tu solicitud de uso de horas compensatorias del {solicitud.Fecha:dd/MM/yyyy} fue rechazada.",
            nameof(SolicitudUsoHorasCompensatorias),
            solicitud.Id,
            utcNow,
            cancellationToken);
    }

    private Task NotifySolicitudUsoCanceladaAsync(SolicitudUsoHorasCompensatorias solicitud, int actorUserId, DateTime utcNow, CancellationToken cancellationToken)
    {
        return NotifyAsync(
            solicitud.EmpleadoId == actorUserId ? Enumerable.Empty<int>() : [solicitud.EmpleadoId],
            TipoNotificacion.SolicitudUsoHorasCancelada,
            "Solicitud de uso de horas cancelada",
            $"La solicitud de uso de horas compensatorias del {solicitud.Fecha:dd/MM/yyyy} fue cancelada.",
            nameof(SolicitudUsoHorasCompensatorias),
            solicitud.Id,
            utcNow,
            cancellationToken);
    }

    private Task NotifyMovimientoBancoHorasCreadoAsync(MovimientoBancoHoras movimiento, string mensaje, DateTime utcNow, CancellationToken cancellationToken)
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

    private async Task EnsureBossCanActOnEmployeeAsync(int jefeId, int empleadoId, CancellationToken cancellationToken)
    {
        if (!await _queries.IsActiveBossOfEmployeeAsync(jefeId, empleadoId, cancellationToken))
        {
            throw new UnauthorizedAccessException("El usuario no es jefe activo del empleado de la solicitud.");
        }
    }

    private async Task<SolicitudUsoHorasCompensatorias> GetEntityOrThrowAsync(int id, CancellationToken cancellationToken)
    {
        return await _queries.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Solicitud de uso de horas compensatorias no encontrada.");
    }

    private async Task<SolicitudUsoHorasCompensatoriasDetailsDto> GetDetailsOrThrowAsync(int id, CancellationToken cancellationToken)
    {
        return await _queries.GetDetailsAsync(id, cancellationToken)
            ?? throw new NotFoundException("Solicitud de uso de horas compensatorias no encontrada.");
    }

    private static MovimientoBancoHoras CreateMovimientoBancoHoras(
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

    private static HistorialSolicitudUsoHorasCompensatorias CreateHistory(
        int solicitudId,
        EstadoSolicitudUsoHorasCompensatorias? previous,
        EstadoSolicitudUsoHorasCompensatorias next,
        AccionHistorialSolicitudUsoHorasCompensatorias action,
        int actorUserId,
        DateTime utcNow,
        string? comment)
    {
        return new HistorialSolicitudUsoHorasCompensatorias
        {
            SolicitudUsoHorasCompensatoriasId = solicitudId,
            EstadoAnterior = previous,
            EstadoNuevo = next,
            Accion = action,
            RealizadoPorUsuarioId = actorUserId,
            FechaHora = utcNow,
            Comentario = NormalizeOptional(comment)
        };
    }

    private static void ValidateSolicitudInput(DateOnly fecha, TimeOnly horaDesde, TimeOnly horaHasta, string motivo)
    {
        if (fecha == default)
        {
            throw new ApplicationValidationException("La fecha es obligatoria.");
        }

        if (horaDesde == horaHasta)
        {
            throw new ApplicationValidationException("La hora hasta debe ser diferente a la hora desde.");
        }

        ValidateReason(motivo, "Debe indicar el motivo de uso de horas compensatorias.");
    }

    private static int CalculateMinutes(DateOnly fecha, TimeOnly horaDesde, TimeOnly horaHasta)
    {
        var start = fecha.ToDateTime(horaDesde);
        var end = fecha.ToDateTime(horaHasta);
        if (end <= start)
        {
            end = end.AddDays(1);
        }

        return (int)(end - start).TotalMinutes;
    }

    private static void EnsureBoss(SolicitudUsoHorasCompensatoriasActor actor)
    {
        if (!actor.EsJefeSector)
        {
            throw new UnauthorizedAccessException("Se requiere rol Jefe.");
        }
    }

    private static void EnsureRrhhOrAdmin(SolicitudUsoHorasCompensatoriasActor actor)
    {
        if (!actor.EsRecursosHumanos && !actor.EsAdministrador)
        {
            throw new UnauthorizedAccessException("Se requiere rol RecursosHumanos o Administrador.");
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
