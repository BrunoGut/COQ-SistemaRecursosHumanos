using Application.Common.Contracts;
using Application.Common.Exceptions;
using Application.Common.Security;
using Application.Notificaciones;
using Domain.Entities;
using Domain.Enums;

namespace Application.SolicitudesHorasExtras;

internal sealed class SolicitudHoraExtraService : ISolicitudHoraExtraService
{
    private const int DefaultHistorialPageSize = 500;
    private const int MaxHistorialPageSize = 1000;

    private readonly ISolicitudHoraExtraCommands _commands;
    private readonly ISolicitudHoraExtraQueries _queries;
    private readonly INotificacionCommands _notificacionCommands;
    private readonly IUsuarioQueries _usuarioQueries;
    private readonly IBancoHorasQueries _bancoHorasQueries;

    public SolicitudHoraExtraService(
        ISolicitudHoraExtraQueries queries,
        ISolicitudHoraExtraCommands commands,
        IUsuarioQueries usuarioQueries,
        IBancoHorasQueries bancoHorasQueries,
        INotificacionCommands notificacionCommands)
    {
        _queries = queries;
        _commands = commands;
        _usuarioQueries = usuarioQueries;
        _bancoHorasQueries = bancoHorasQueries;
        _notificacionCommands = notificacionCommands;
    }

    public Task<SolicitudHoraExtraDetailsDto> CreateOwnAsync(CreateSolicitudHoraExtraRequest request, SolicitudHoraExtraActor actor, CancellationToken cancellationToken)
    {
        return CreateInternalAsync(
            actor.UsuarioId,
            request.Fecha,
            request.HoraEntrada,
            request.HoraSalida,
            request.DescripcionTareas,
            request.TipoCompensacion,
            request.ObservacionesEmpleado,
            actor,
            cancellationToken);
    }

    public Task<SolicitudHoraExtraDetailsDto> CreateForEmployeeAsync(CreateSolicitudHoraExtraAdminRequest request, SolicitudHoraExtraActor actor, CancellationToken cancellationToken)
    {
        EnsureAdmin(actor);
        return CreateInternalAsync(
            request.EmpleadoId,
            request.Fecha,
            request.HoraEntrada,
            request.HoraSalida,
            request.DescripcionTareas,
            request.TipoCompensacion,
            request.ObservacionesEmpleado,
            actor,
            cancellationToken);
    }

    public async Task<IReadOnlyCollection<SolicitudHoraExtraListItemDto>> ListMineAsync(SolicitudHoraExtraEmpleadoFilter filter, SolicitudHoraExtraActor actor, CancellationToken cancellationToken)
    {
        return await _queries.ListMineAsync(actor.UsuarioId, filter, cancellationToken);
    }

    public async Task<SolicitudHoraExtraDetailsDto> GetMineByIdAsync(int id, SolicitudHoraExtraActor actor, CancellationToken cancellationToken)
    {
        var solicitud = await GetDetailsOrThrowAsync(id, cancellationToken);
        if (solicitud.EmpleadoId != actor.UsuarioId)
        {
            throw new UnauthorizedAccessException("No puede consultar una solicitud de otro empleado.");
        }

        return solicitud;
    }

    public async Task<SolicitudHoraExtraDetailsDto> UpdateMineAsync(int id, UpdateSolicitudHoraExtraRequest request, SolicitudHoraExtraActor actor, CancellationToken cancellationToken)
    {
        ValidateSolicitudInput(request.Fecha, request.HoraEntrada, request.HoraSalida, request.DescripcionTareas, request.TipoCompensacion);

        var solicitud = await GetEntityOrThrowAsync(id, cancellationToken);
        if (solicitud.EmpleadoId != actor.UsuarioId)
        {
            throw new UnauthorizedAccessException("No puede modificar una solicitud de otro empleado.");
        }

        if (solicitud.Estado != EstadoSolicitudHoraExtra.PendienteAprobacionJefeSector ||
            solicitud.EstadoAprobacionJefeSector != EstadoAprobacionJefeSector.Pendiente ||
            solicitud.JefeSectorAprobadorId.HasValue)
        {
            throw new BusinessRuleException("Solo puede modificar solicitudes pendientes sin actuacion del jefe de sector.");
        }

        await EnsureNoOverlapAsync(solicitud.EmpleadoId, request.Fecha, request.HoraEntrada, request.HoraSalida, solicitud.Id, cancellationToken);

        solicitud.Fecha = request.Fecha;
        solicitud.HoraEntrada = request.HoraEntrada;
        solicitud.HoraSalida = request.HoraSalida;
        solicitud.CantidadMinutos = CalculateMinutes(request.Fecha, request.HoraEntrada, request.HoraSalida);
        solicitud.DescripcionTareas = request.DescripcionTareas.Trim();
        solicitud.TipoCompensacion = request.TipoCompensacion;
        solicitud.ObservacionesEmpleado = NormalizeOptional(request.ObservacionesEmpleado);

        await _commands.UpdateAsync(
            solicitud,
            [CreateHistory(solicitud.Id, solicitud.Estado, solicitud.Estado, AccionHistorialSolicitudHoraExtra.Modificada, actor.UsuarioId, DateTime.UtcNow, "Solicitud modificada por el empleado.")],
            cancellationToken);

        return await GetDetailsOrThrowAsync(id, cancellationToken);
    }

    public async Task CancelMineAsync(int id, CancelSolicitudHoraExtraRequest request, SolicitudHoraExtraActor actor, CancellationToken cancellationToken)
    {
        var solicitud = await GetEntityOrThrowAsync(id, cancellationToken);
        if (solicitud.EmpleadoId != actor.UsuarioId)
        {
            throw new UnauthorizedAccessException("No puede cancelar una solicitud de otro empleado.");
        }

        if (solicitud.Estado is not (EstadoSolicitudHoraExtra.PendienteAprobacionJefeSector or EstadoSolicitudHoraExtra.PendienteAprobacionRrhh))
        {
            throw new BusinessRuleException("El empleado solo puede cancelar solicitudes pendientes de aprobacion.");
        }

        if (HadAnyApprovalOrResolution(solicitud) && string.IsNullOrWhiteSpace(request.Motivo))
        {
            throw new ApplicationValidationException("Debe indicar un motivo para cancelar una solicitud que ya tuvo una aprobacion o resolucion.");
        }

        var previous = solicitud.Estado;
        var utcNow = DateTime.UtcNow;
        solicitud.Estado = EstadoSolicitudHoraExtra.Cancelada;
        solicitud.FechaCancelacion = utcNow;
        solicitud.CanceladoPorUsuarioId = actor.UsuarioId;
        solicitud.MotivoCancelacion = NormalizeOptional(request.Motivo);

        await _commands.UpdateAsync(
            solicitud,
            [CreateHistory(solicitud.Id, previous, solicitud.Estado, AccionHistorialSolicitudHoraExtra.CanceladaPorEmpleado, actor.UsuarioId, utcNow, solicitud.MotivoCancelacion)],
            cancellationToken);

        await NotifySolicitudHoraExtraCanceladaAsync(solicitud, previous, actor.UsuarioId, utcNow, cancellationToken);
    }

    public async Task<IReadOnlyCollection<SolicitudHoraExtraListItemDto>> ListPendingForBossAsync(SolicitudHoraExtraJefeSectorFilter filter, SolicitudHoraExtraActor actor, CancellationToken cancellationToken)
    {
        EnsureBoss(actor);
        return await _queries.ListPendingForBossAsync(actor.UsuarioId, filter, cancellationToken);
    }

    public async Task<IReadOnlyCollection<SolicitudHoraExtraListItemDto>> ListApprovedForBossAsync(SolicitudHoraExtraJefeSectorFilter filter, SolicitudHoraExtraActor actor, CancellationToken cancellationToken)
    {
        EnsureBoss(actor);
        return await _queries.ListApprovedForBossAsync(actor.UsuarioId, filter, cancellationToken);
    }

    public async Task<SolicitudHoraExtraDetailsDto> GetForBossAsync(int id, SolicitudHoraExtraActor actor, CancellationToken cancellationToken)
    {
        EnsureBoss(actor);
        var solicitud = await GetDetailsOrThrowAsync(id, cancellationToken);
        await EnsureBossCanActOnEmployeeAsync(actor.UsuarioId, solicitud.EmpleadoId, cancellationToken);
        return solicitud;
    }

    public Task ApproveAsBossAsync(int id, SolicitudHoraExtraActor actor, CancellationToken cancellationToken)
    {
        EnsureBoss(actor);
        return ResolveBossApprovalAsync(id, actor.UsuarioId, true, null, requireBossAssignment: true, allowOwnRequest: false, cancellationToken);
    }

    public Task RejectAsBossAsync(int id, RechazarSolicitudHoraExtraRequest request, SolicitudHoraExtraActor actor, CancellationToken cancellationToken)
    {
        EnsureBoss(actor);
        return ResolveBossApprovalAsync(id, actor.UsuarioId, false, request.Motivo, requireBossAssignment: true, allowOwnRequest: false, cancellationToken);
    }

    public async Task MarkFulfilledAsBossAsync(int id, MarcarSolicitudHoraExtraCumplidaRequest request, SolicitudHoraExtraActor actor, CancellationToken cancellationToken)
    {
        EnsureBoss(actor);
        var solicitud = await GetEntityOrThrowAsync(id, cancellationToken);
        await EnsureBossCanActOnEmployeeAsync(actor.UsuarioId, solicitud.EmpleadoId, cancellationToken);
        await MarkFulfilledInternalAsync(solicitud, request, actor.UsuarioId, cancellationToken);
    }

    public async Task<IReadOnlyCollection<SolicitudHoraExtraListItemDto>> ListPendingForRrhhAsync(SolicitudHoraExtraRrhhFilter filter, SolicitudHoraExtraActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        return await _queries.ListPendingForRrhhAsync(filter, cancellationToken);
    }

    public async Task<IReadOnlyCollection<SolicitudHoraExtraListItemDto>> ListApprovedForRrhhAsync(SolicitudHoraExtraRrhhFilter filter, SolicitudHoraExtraActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        return await _queries.ListApprovedForRrhhAsync(filter, cancellationToken);
    }

    public async Task<SolicitudHoraExtraDetailsDto> GetForRrhhAsync(int id, SolicitudHoraExtraActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        var solicitud = await GetDetailsOrThrowAsync(id, cancellationToken);
        if (solicitud.EstadoAprobacionJefeSector != EstadoAprobacionJefeSector.Aprobada)
        {
            throw new BusinessRuleException("Recursos Humanos solo puede consultar solicitudes aprobadas por jefe de sector.");
        }

        return solicitud;
    }

    public Task ApproveAsRrhhAsync(int id, SolicitudHoraExtraActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        return ResolveRrhhApprovalAsync(id, actor.UsuarioId, true, null, allowOwnRequest: actor.EsAdministrador || actor.EsRecursosHumanos, cancellationToken);
    }

    public Task RejectAsRrhhAsync(int id, RechazarSolicitudHoraExtraRequest request, SolicitudHoraExtraActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        return ResolveRrhhApprovalAsync(id, actor.UsuarioId, false, request.Motivo, allowOwnRequest: actor.EsAdministrador || actor.EsRecursosHumanos, cancellationToken);
    }

    public async Task MarkFulfilledAsRrhhAsync(int id, MarcarSolicitudHoraExtraCumplidaRequest request, SolicitudHoraExtraActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        var solicitud = await GetEntityOrThrowAsync(id, cancellationToken);
        await MarkFulfilledInternalAsync(solicitud, request, actor.UsuarioId, cancellationToken);
    }

    public async Task<IReadOnlyCollection<SolicitudHoraExtraListItemDto>> ListAllAsync(SolicitudHoraExtraAdminFilter filter, SolicitudHoraExtraActor actor, CancellationToken cancellationToken)
    {
        EnsureAdmin(actor);
        return await _queries.ListAllAsync(filter, cancellationToken);
    }

    public async Task<SolicitudHoraExtraDetailsDto> GetByIdForAdminAsync(int id, SolicitudHoraExtraActor actor, CancellationToken cancellationToken)
    {
        EnsureAdmin(actor);
        return await GetDetailsOrThrowAsync(id, cancellationToken);
    }

    public Task ApproveAsAdminAsync(int id, SolicitudHoraExtraActor actor, CancellationToken cancellationToken)
    {
        EnsureAdmin(actor);
        return ResolveCurrentApprovalAsAdminAsync(id, actor.UsuarioId, approved: true, rejectReason: null, cancellationToken);
    }

    public Task RejectAsAdminAsync(int id, RechazarSolicitudHoraExtraRequest request, SolicitudHoraExtraActor actor, CancellationToken cancellationToken)
    {
        EnsureAdmin(actor);
        return ResolveCurrentApprovalAsAdminAsync(id, actor.UsuarioId, approved: false, rejectReason: request.Motivo, cancellationToken);
    }

    public Task ResolveBossApprovalAsAdminAsync(int id, ResolverAprobacionSolicitudHoraExtraRequest request, SolicitudHoraExtraActor actor, CancellationToken cancellationToken)
    {
        EnsureAdmin(actor);
        return ResolveBossApprovalAsync(id, actor.UsuarioId, request.Aprobada, request.MotivoRechazo, requireBossAssignment: false, allowOwnRequest: true, cancellationToken);
    }

    public Task ResolveRrhhApprovalAsAdminAsync(int id, ResolverAprobacionSolicitudHoraExtraRequest request, SolicitudHoraExtraActor actor, CancellationToken cancellationToken)
    {
        EnsureAdmin(actor);
        return ResolveRrhhApprovalAsync(id, actor.UsuarioId, request.Aprobada, request.MotivoRechazo, allowOwnRequest: true, cancellationToken);
    }

    public async Task CancelAsManagementAsync(int id, CancelSolicitudHoraExtraRequest request, SolicitudHoraExtraActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        var solicitud = await GetEntityOrThrowAsync(id, cancellationToken);

        if (solicitud.Estado == EstadoSolicitudHoraExtra.Cumplida)
        {
            throw new BusinessRuleException("Una solicitud cumplida no puede cancelarse desde esta operacion.");
        }

        if (solicitud.Estado is not (EstadoSolicitudHoraExtra.PendienteAprobacionJefeSector or EstadoSolicitudHoraExtra.PendienteAprobacionRrhh or EstadoSolicitudHoraExtra.Aprobada or EstadoSolicitudHoraExtra.Rechazada))
        {
            throw new BusinessRuleException("Solo se pueden cancelar solicitudes pendientes, aprobadas o rechazadas.");
        }

        if (HadAnyApprovalOrResolution(solicitud) && string.IsNullOrWhiteSpace(request.Motivo))
        {
            throw new ApplicationValidationException("Debe indicar un motivo para cancelar una solicitud que ya tuvo una aprobacion o resolucion.");
        }

        var previous = solicitud.Estado;
        var utcNow = DateTime.UtcNow;
        solicitud.Estado = EstadoSolicitudHoraExtra.Cancelada;
        solicitud.FechaCancelacion = utcNow;
        solicitud.CanceladoPorUsuarioId = actor.UsuarioId;
        solicitud.MotivoCancelacion = NormalizeOptional(request.Motivo);
        var action = actor.EsAdministrador
            ? AccionHistorialSolicitudHoraExtra.CanceladaPorAdministrador
            : AccionHistorialSolicitudHoraExtra.CanceladaPorRecursosHumanos;

        await _commands.UpdateAsync(
            solicitud,
            [CreateHistory(solicitud.Id, previous, solicitud.Estado, action, actor.UsuarioId, utcNow, solicitud.MotivoCancelacion)],
            cancellationToken);

        await NotifySolicitudHoraExtraCanceladaAsync(solicitud, previous, actor.UsuarioId, utcNow, cancellationToken);
    }

    public async Task MarkFulfilledAsAdminAsync(int id, MarcarSolicitudHoraExtraCumplidaRequest request, SolicitudHoraExtraActor actor, CancellationToken cancellationToken)
    {
        EnsureAdmin(actor);
        var solicitud = await GetEntityOrThrowAsync(id, cancellationToken);
        await MarkFulfilledInternalAsync(solicitud, request, actor.UsuarioId, cancellationToken);
    }

    public async Task<IReadOnlyCollection<HistorialSolicitudHoraExtraDto>> GetHistorialAsync(int solicitudId, SolicitudHoraExtraActor actor, CancellationToken cancellationToken)
    {
        var solicitud = await GetEntityOrThrowAsync(solicitudId, cancellationToken);
        if (!actor.EsAdministrador && solicitud.EmpleadoId != actor.UsuarioId)
        {
            if (actor.EsJefeSector)
            {
                await EnsureBossCanActOnEmployeeAsync(actor.UsuarioId, solicitud.EmpleadoId, cancellationToken);
            }
            else if (!actor.EsRecursosHumanos)
            {
                throw new UnauthorizedAccessException("No puede consultar el historial de esta solicitud.");
            }
        }

        return await _queries.GetHistorialAsync(solicitudId, cancellationToken);
    }

    public async Task<IReadOnlyCollection<HistorialSolicitudHoraExtraDto>> SearchHistorialAsync(
        HistorialSolicitudHoraExtraFilter filter,
        HistorialSolicitudHoraExtraPagination pagination,
        SolicitudHoraExtraActor actor,
        CancellationToken cancellationToken)
    {
        if (!actor.EsAdministrador && !actor.EsRecursosHumanos && !actor.EsJefeSector)
        {
            throw new UnauthorizedAccessException("No puede buscar movimientos de historial.");
        }

        ValidateHistorialFilter(filter);
        var normalizedPagination = NormalizeHistorialPagination(pagination);
        int? jefeId = actor.EsAdministrador || actor.EsRecursosHumanos ? null : actor.UsuarioId;

        return await _queries.SearchHistorialAsync(
            filter,
            jefeId,
            normalizedPagination.RegistrosOmitidos,
            normalizedPagination.MaxRegistros,
            cancellationToken);
    }

    private async Task<SolicitudHoraExtraDetailsDto> CreateInternalAsync(
        int empleadoId,
        DateOnly fecha,
        TimeOnly horaEntrada,
        TimeOnly horaSalida,
        string descripcionTareas,
        TipoCompensacionHoraExtra tipoCompensacion,
        string? observacionesEmpleado,
        SolicitudHoraExtraActor actor,
        CancellationToken cancellationToken)
    {
        ValidateSolicitudInput(fecha, horaEntrada, horaSalida, descripcionTareas, tipoCompensacion);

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

        if (empleadoId != actor.UsuarioId && !actor.EsAdministrador)
        {
            throw new UnauthorizedAccessException("Solo un administrador puede crear solicitudes para otro empleado.");
        }

        await EnsureNoOverlapAsync(empleadoId, fecha, horaEntrada, horaSalida, null, cancellationToken);

        var utcNow = DateTime.UtcNow;
        var solicitud = new SolicitudHoraExtra
        {
            EmpleadoId = empleadoId,
            SectorId = empleado.SectorId.Value,
            EstadoAprobacionJefeSector = EstadoAprobacionJefeSector.Pendiente,
            EstadoAprobacionRrhh = EstadoAprobacionRrhh.Pendiente,
            Fecha = fecha,
            HoraEntrada = horaEntrada,
            HoraSalida = horaSalida,
            CantidadMinutos = CalculateMinutes(fecha, horaEntrada, horaSalida),
            DescripcionTareas = descripcionTareas.Trim(),
            TipoCompensacion = tipoCompensacion,
            Estado = EstadoSolicitudHoraExtra.PendienteAprobacionJefeSector,
            ObservacionesEmpleado = NormalizeOptional(observacionesEmpleado),
            FechaSolicitud = utcNow
        };

        var historial = new HistorialSolicitudHoraExtra
        {
            SolicitudHoraExtra = solicitud,
            EstadoAnterior = null,
            EstadoNuevo = solicitud.Estado,
            Accion = AccionHistorialSolicitudHoraExtra.Creada,
            RealizadoPorUsuarioId = actor.UsuarioId,
            FechaHora = utcNow,
            Comentario = "Solicitud creada."
        };

        await _commands.AddAsync(solicitud, historial, cancellationToken);
        await NotifySolicitudHoraExtraCreadaAsync(solicitud, utcNow, cancellationToken);
        return await GetDetailsOrThrowAsync(solicitud.Id, cancellationToken);
    }

    private async Task ResolveBossApprovalAsync(int id, int actorUserId, bool approved, string? rejectReason, bool requireBossAssignment, bool allowOwnRequest, CancellationToken cancellationToken)
    {
        var solicitud = await GetEntityOrThrowAsync(id, cancellationToken);

        if (!allowOwnRequest && solicitud.EmpleadoId == actorUserId)
        {
            throw new BusinessRuleException("Nadie puede aprobar o rechazar su propia solicitud.");
        }

        if (requireBossAssignment)
        {
            await EnsureBossCanActOnEmployeeAsync(actorUserId, solicitud.EmpleadoId, cancellationToken);
        }

        EnsureNotCancelledForDecision(solicitud, approved);

        if (solicitud.Estado != EstadoSolicitudHoraExtra.PendienteAprobacionJefeSector ||
            solicitud.EstadoAprobacionJefeSector != EstadoAprobacionJefeSector.Pendiente ||
            solicitud.JefeSectorAprobadorId.HasValue)
        {
            throw new BusinessRuleException("La solicitud no esta pendiente de aprobacion del jefe de sector.");
        }

        if (!approved)
        {
            ValidateReason(rejectReason, "Debe indicar el motivo de rechazo del jefe de sector.");
        }

        var previous = solicitud.Estado;
        var utcNow = DateTime.UtcNow;
        solicitud.JefeSectorAprobadorId = actorUserId;
        solicitud.FechaAprobacionJefeSector = utcNow;

        var historial = new List<HistorialSolicitudHoraExtra>();
        if (approved)
        {
            solicitud.EstadoAprobacionJefeSector = EstadoAprobacionJefeSector.Aprobada;
            solicitud.Estado = EstadoSolicitudHoraExtra.PendienteAprobacionRrhh;
            historial.Add(CreateHistory(solicitud.Id, previous, solicitud.Estado, AccionHistorialSolicitudHoraExtra.AprobadaPorJefeSector, actorUserId, utcNow, "Solicitud aprobada por jefe de sector."));
            historial.Add(CreateHistory(solicitud.Id, solicitud.Estado, solicitud.Estado, AccionHistorialSolicitudHoraExtra.EnviadaARecursosHumanos, actorUserId, utcNow, "Solicitud enviada a Recursos Humanos."));
        }
        else
        {
            solicitud.EstadoAprobacionJefeSector = EstadoAprobacionJefeSector.Rechazada;
            solicitud.MotivoRechazoJefeSector = rejectReason!.Trim();
            solicitud.Estado = EstadoSolicitudHoraExtra.Rechazada;
            historial.Add(CreateHistory(solicitud.Id, previous, solicitud.Estado, AccionHistorialSolicitudHoraExtra.RechazadaPorJefeSector, actorUserId, utcNow, solicitud.MotivoRechazoJefeSector));
        }

        await _commands.UpdateAsync(solicitud, historial, cancellationToken);

        if (approved)
        {
            await NotifySolicitudHoraExtraAprobadaPorJefeAsync(solicitud, utcNow, cancellationToken);
        }
        else
        {
            await NotifySolicitudHoraExtraRechazadaAsync(solicitud, "Tu solicitud de hora extra fue rechazada por el jefe de sector.", utcNow, cancellationToken);
        }
    }

    private async Task ResolveRrhhApprovalAsync(int id, int actorUserId, bool approved, string? rejectReason, bool allowOwnRequest, CancellationToken cancellationToken)
    {
        var solicitud = await GetEntityOrThrowAsync(id, cancellationToken);

        if (!allowOwnRequest && solicitud.EmpleadoId == actorUserId)
        {
            throw new BusinessRuleException("Nadie puede aprobar o rechazar su propia solicitud.");
        }

        EnsureNotCancelledForDecision(solicitud, approved);

        EnsureCanResolveRrhhApproval(solicitud);

        if (!approved)
        {
            ValidateReason(rejectReason, "Debe indicar el motivo de rechazo de Recursos Humanos.");
        }

        var previous = solicitud.Estado;
        var utcNow = DateTime.UtcNow;
        solicitud.UsuarioRrhhAprobadorId = actorUserId;
        solicitud.FechaAprobacionRrhh = utcNow;

        if (approved)
        {
            solicitud.EstadoAprobacionRrhh = EstadoAprobacionRrhh.Aprobada;
            solicitud.Estado = EstadoSolicitudHoraExtra.Aprobada;
            await _commands.UpdateAsync(
                solicitud,
                [CreateHistory(solicitud.Id, previous, solicitud.Estado, AccionHistorialSolicitudHoraExtra.AprobadaPorRecursosHumanos, actorUserId, utcNow, "Solicitud aprobada por Recursos Humanos.")],
                cancellationToken);
            await NotifySolicitudHoraExtraAprobadaAsync(solicitud, "Tu solicitud de hora extra fue aprobada por Recursos Humanos.", utcNow, cancellationToken);
        }
        else
        {
            solicitud.EstadoAprobacionRrhh = EstadoAprobacionRrhh.Rechazada;
            solicitud.MotivoRechazoRrhh = rejectReason!.Trim();
            solicitud.Estado = EstadoSolicitudHoraExtra.Rechazada;
            await _commands.UpdateAsync(
                solicitud,
                [CreateHistory(solicitud.Id, previous, solicitud.Estado, AccionHistorialSolicitudHoraExtra.RechazadaPorRecursosHumanos, actorUserId, utcNow, solicitud.MotivoRechazoRrhh)],
                cancellationToken);
            await NotifySolicitudHoraExtraRechazadaAsync(solicitud, "Tu solicitud de hora extra fue rechazada por Recursos Humanos.", utcNow, cancellationToken);
        }
    }

    private async Task ResolveCurrentApprovalAsAdminAsync(int id, int actorUserId, bool approved, string? rejectReason, CancellationToken cancellationToken)
    {
        var solicitud = await GetEntityOrThrowAsync(id, cancellationToken);
        EnsureNotCancelledForDecision(solicitud, approved);

        if (IsPendingBossApproval(solicitud))
        {
            await ResolveBossApprovalAsync(id, actorUserId, approved, rejectReason, requireBossAssignment: false, allowOwnRequest: true, cancellationToken);
            return;
        }

        if (IsPendingRrhhApproval(solicitud))
        {
            await ResolveRrhhApprovalAsync(id, actorUserId, approved, rejectReason, allowOwnRequest: true, cancellationToken);
            return;
        }

        throw new BusinessRuleException("La solicitud no tiene una aprobacion pendiente para resolver.");
    }

    private async Task MarkFulfilledInternalAsync(SolicitudHoraExtra solicitud, MarcarSolicitudHoraExtraCumplidaRequest request, int actorUserId, CancellationToken cancellationToken)
    {
        if (solicitud.Estado != EstadoSolicitudHoraExtra.Aprobada ||
            solicitud.EstadoAprobacionJefeSector != EstadoAprobacionJefeSector.Aprobada ||
            solicitud.EstadoAprobacionRrhh != EstadoAprobacionRrhh.Aprobada)
        {
            throw new BusinessRuleException("Solo una solicitud aprobada por jefe de sector y Recursos Humanos puede marcarse como cumplida.");
        }

        if (request.HoraEntradaReal.HasValue != request.HoraSalidaReal.HasValue)
        {
            throw new ApplicationValidationException("Debe indicar hora de entrada real y hora de salida real, o ninguna de ellas.");
        }

        var horaEntradaReal = request.HoraEntradaReal ?? solicitud.HoraEntrada;
        var horaSalidaReal = request.HoraSalidaReal ?? solicitud.HoraSalida;
        var minutosReales = CalculateMinutes(solicitud.Fecha, horaEntradaReal, horaSalidaReal);
        var previous = solicitud.Estado;
        var utcNow = DateTime.UtcNow;
        var hasRealTimeDifference = horaEntradaReal != solicitud.HoraEntrada ||
            horaSalidaReal != solicitud.HoraSalida ||
            minutosReales != solicitud.CantidadMinutos;

        solicitud.HoraEntradaReal = horaEntradaReal;
        solicitud.HoraSalidaReal = horaSalidaReal;
        solicitud.CantidadMinutosReal = minutosReales;
        solicitud.FechaCumplimiento = utcNow;
        solicitud.CumplimientoConfirmadoPorUsuarioId = actorUserId;
        solicitud.Estado = EstadoSolicitudHoraExtra.Cumplida;

        var historial = new List<HistorialSolicitudHoraExtra>();
        if (hasRealTimeDifference)
        {
            historial.Add(CreateHistory(solicitud.Id, previous, previous, AccionHistorialSolicitudHoraExtra.HorarioRealModificado, actorUserId, utcNow, "Horario real registrado con diferencia respecto del autorizado."));
        }

        historial.Add(CreateHistory(solicitud.Id, previous, solicitud.Estado, AccionHistorialSolicitudHoraExtra.MarcadaComoCumplida, actorUserId, utcNow, NormalizeOptional(request.Comentario) ?? "Solicitud marcada como cumplida."));

        if (solicitud.TipoCompensacion == TipoCompensacionHoraExtra.Compensatoria)
        {
            if (await _bancoHorasQueries.ExistsActiveForSolicitudHoraExtraAsync(solicitud.Id, cancellationToken))
            {
                throw new ConflictException("La solicitud ya tiene un credito activo en el banco de horas.");
            }

            var movimiento = CreateMovimientoBancoHoras(
                solicitud.EmpleadoId,
                solicitud.Id,
                solicitud.CantidadMinutosReal ?? solicitud.CantidadMinutos,
                actorUserId,
                utcNow);

            await _commands.UpdateWithBancoMovimientoAsync(solicitud, historial, movimiento, cancellationToken);
            await NotifySolicitudHoraExtraCumplidaCompensatoriaAsync(solicitud, movimiento.Id, utcNow, cancellationToken);
            return;
        }

        await _commands.UpdateAsync(solicitud, historial, cancellationToken);
        await NotifySolicitudHoraExtraCumplidaPagaAsync(solicitud, utcNow, cancellationToken);
    }

    private async Task NotifySolicitudHoraExtraCreadaAsync(SolicitudHoraExtra solicitud, DateTime utcNow, CancellationToken cancellationToken)
    {
        var jefes = await _usuarioQueries.GetActiveBossesByEmployeeAsync(solicitud.EmpleadoId, cancellationToken);
        await NotifyAsync(
            jefes.Select(jefe => jefe.Id),
            TipoNotificacion.SolicitudHoraExtraCreada,
            "Solicitud de hora extra creada",
            $"Hay una solicitud de hora extra pendiente para el {solicitud.Fecha:dd/MM/yyyy}.",
            nameof(SolicitudHoraExtra),
            solicitud.Id,
            utcNow,
            cancellationToken);
    }

    private async Task NotifySolicitudHoraExtraAprobadaPorJefeAsync(SolicitudHoraExtra solicitud, DateTime utcNow, CancellationToken cancellationToken)
    {
        await NotifySolicitudHoraExtraAprobadaAsync(
            solicitud,
            "Tu solicitud de hora extra fue aprobada por el jefe de sector y enviada a Recursos Humanos.",
            utcNow,
            cancellationToken);

        var rrhh = await _usuarioQueries.GetActiveUsersByRoleNameAsync(RoleNames.RecursosHumanos, cancellationToken);
        await NotifyAsync(
            rrhh.Select(usuario => usuario.Id),
            TipoNotificacion.SolicitudHoraExtraAprobada,
            "Solicitud de hora extra pendiente de RRHH",
            $"La solicitud de hora extra del {solicitud.Fecha:dd/MM/yyyy} fue aprobada por el jefe de sector y requiere revision de RRHH.",
            nameof(SolicitudHoraExtra),
            solicitud.Id,
            utcNow,
            cancellationToken);
    }

    private Task NotifySolicitudHoraExtraAprobadaAsync(SolicitudHoraExtra solicitud, string mensaje, DateTime utcNow, CancellationToken cancellationToken)
    {
        return NotifyAsync(
            [solicitud.EmpleadoId],
            TipoNotificacion.SolicitudHoraExtraAprobada,
            "Solicitud de hora extra aprobada",
            mensaje,
            nameof(SolicitudHoraExtra),
            solicitud.Id,
            utcNow,
            cancellationToken);
    }

    private Task NotifySolicitudHoraExtraRechazadaAsync(SolicitudHoraExtra solicitud, string mensaje, DateTime utcNow, CancellationToken cancellationToken)
    {
        return NotifyAsync(
            [solicitud.EmpleadoId],
            TipoNotificacion.SolicitudHoraExtraRechazada,
            "Solicitud de hora extra rechazada",
            mensaje,
            nameof(SolicitudHoraExtra),
            solicitud.Id,
            utcNow,
            cancellationToken);
    }

    private async Task NotifySolicitudHoraExtraCanceladaAsync(SolicitudHoraExtra solicitud, EstadoSolicitudHoraExtra previous, int actorUserId, DateTime utcNow, CancellationToken cancellationToken)
    {
        var destinatarios = new List<int>();
        if (solicitud.EmpleadoId != actorUserId)
        {
            destinatarios.Add(solicitud.EmpleadoId);
        }

        var jefes = await _usuarioQueries.GetActiveBossesByEmployeeAsync(solicitud.EmpleadoId, cancellationToken);
        destinatarios.AddRange(jefes.Select(jefe => jefe.Id));

        if (previous is EstadoSolicitudHoraExtra.PendienteAprobacionRrhh or EstadoSolicitudHoraExtra.Aprobada)
        {
            var rrhh = await _usuarioQueries.GetActiveUsersByRoleNameAsync(RoleNames.RecursosHumanos, cancellationToken);
            destinatarios.AddRange(rrhh.Select(usuario => usuario.Id));
        }

        await NotifyAsync(
            destinatarios.Where(usuarioId => usuarioId != actorUserId),
            TipoNotificacion.SolicitudHoraExtraCancelada,
            "Solicitud de hora extra cancelada",
            $"La solicitud de hora extra del {solicitud.Fecha:dd/MM/yyyy} fue cancelada.",
            nameof(SolicitudHoraExtra),
            solicitud.Id,
            utcNow,
            cancellationToken);
    }

    private async Task NotifySolicitudHoraExtraCumplidaPagaAsync(SolicitudHoraExtra solicitud, DateTime utcNow, CancellationToken cancellationToken)
    {
        var rrhh = await _usuarioQueries.GetActiveUsersByRoleNameAsync(RoleNames.RecursosHumanos, cancellationToken);
        await NotifyAsync(
            rrhh.Select(usuario => usuario.Id),
            TipoNotificacion.SolicitudHoraExtraCumplida,
            "Solicitud de hora extra cumplida",
            $"La solicitud paga del {solicitud.Fecha:dd/MM/yyyy} fue marcada como cumplida y puede liquidarse.",
            nameof(SolicitudHoraExtra),
            solicitud.Id,
            utcNow,
            cancellationToken);
    }

    private async Task NotifySolicitudHoraExtraCumplidaCompensatoriaAsync(SolicitudHoraExtra solicitud, int movimientoBancoHorasId, DateTime utcNow, CancellationToken cancellationToken)
    {
        await NotifyAsync(
            [solicitud.EmpleadoId],
            TipoNotificacion.SolicitudHoraExtraCumplida,
            "Solicitud de hora extra cumplida",
            $"Tu solicitud compensatoria del {solicitud.Fecha:dd/MM/yyyy} fue marcada como cumplida.",
            nameof(SolicitudHoraExtra),
            solicitud.Id,
            utcNow,
            cancellationToken);

        await NotifyAsync(
            [solicitud.EmpleadoId],
            TipoNotificacion.MovimientoBancoHorasCreado,
            "Credito en banco de horas",
            "Se genero un credito en tu banco de horas por una solicitud de hora extra compensatoria.",
            nameof(MovimientoBancoHoras),
            movimientoBancoHorasId,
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

    private async Task EnsureNoOverlapAsync(int empleadoId, DateOnly fecha, TimeOnly horaEntrada, TimeOnly horaSalida, int? excludingId, CancellationToken cancellationToken)
    {
        if (await _queries.ExistsOverlappingActiveAsync(empleadoId, fecha, horaEntrada, horaSalida, excludingId, cancellationToken))
        {
            throw new ConflictException("Ya existe una solicitud activa del empleado con horarios superpuestos.");
        }
    }

    private async Task EnsureBossCanActOnEmployeeAsync(int jefeId, int empleadoId, CancellationToken cancellationToken)
    {
        if (!await _queries.IsActiveBossOfEmployeeAsync(jefeId, empleadoId, cancellationToken))
        {
            throw new UnauthorizedAccessException("El usuario no es jefe activo del empleado de la solicitud.");
        }
    }

    private async Task<SolicitudHoraExtra> GetEntityOrThrowAsync(int id, CancellationToken cancellationToken)
    {
        return await _queries.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Solicitud de hora extra no encontrada.");
    }

    private async Task<SolicitudHoraExtraDetailsDto> GetDetailsOrThrowAsync(int id, CancellationToken cancellationToken)
    {
        return await _queries.GetDetailsAsync(id, cancellationToken)
            ?? throw new NotFoundException("Solicitud de hora extra no encontrada.");
    }

    private static HistorialSolicitudHoraExtra CreateHistory(
        int solicitudId,
        EstadoSolicitudHoraExtra? previous,
        EstadoSolicitudHoraExtra next,
        AccionHistorialSolicitudHoraExtra action,
        int actorUserId,
        DateTime utcNow,
        string? comment)
    {
        return new HistorialSolicitudHoraExtra
        {
            SolicitudHoraExtraId = solicitudId,
            EstadoAnterior = previous,
            EstadoNuevo = next,
            Accion = action,
            RealizadoPorUsuarioId = actorUserId,
            FechaHora = utcNow,
            Comentario = NormalizeOptional(comment)
        };
    }

    private static MovimientoBancoHoras CreateMovimientoBancoHoras(
        int empleadoId,
        int solicitudHoraExtraId,
        int cantidadMinutos,
        int actorUserId,
        DateTime utcNow)
    {
        return new MovimientoBancoHoras
        {
            EmpleadoId = empleadoId,
            SolicitudHoraExtraId = solicitudHoraExtraId,
            TipoMovimiento = TipoMovimientoBancoHoras.Credito,
            CantidadMinutos = cantidadMinutos,
            FechaMovimiento = utcNow,
            Motivo = "Credito por solicitud de hora extra compensatoria cumplida.",
            CreadoPorUsuarioId = actorUserId,
            FechaCreacion = utcNow,
            Anulado = false
        };
    }

    private static void ValidateSolicitudInput(DateOnly fecha, TimeOnly horaEntrada, TimeOnly horaSalida, string descripcionTareas, TipoCompensacionHoraExtra tipoCompensacion)
    {
        if (fecha == default)
        {
            throw new ApplicationValidationException("La fecha es obligatoria.");
        }

        if (horaEntrada == horaSalida)
        {
            throw new ApplicationValidationException("La hora de salida debe ser diferente a la hora de entrada.");
        }

        if (string.IsNullOrWhiteSpace(descripcionTareas))
        {
            throw new ApplicationValidationException("La descripcion de tareas es obligatoria.");
        }

        if (!Enum.IsDefined(tipoCompensacion))
        {
            throw new ApplicationValidationException("El tipo de compensacion no es valido.");
        }
    }

    private static void ValidateHistorialFilter(HistorialSolicitudHoraExtraFilter filter)
    {
        if (filter.FechaDesde.HasValue &&
            filter.FechaHasta.HasValue &&
            filter.FechaDesde.Value > filter.FechaHasta.Value)
        {
            throw new ApplicationValidationException("La fecha desde no puede ser mayor a la fecha hasta.");
        }
    }

    private static NormalizedPagination NormalizeHistorialPagination(HistorialSolicitudHoraExtraPagination pagination)
    {
        var page = NormalizePage(pagination.Pagina);
        var pageSize = NormalizeLimit(pagination.TamanoPagina ?? pagination.Limite, DefaultHistorialPageSize, MaxHistorialPageSize);
        var skippedRows = ((long)page - 1) * pageSize;

        if (skippedRows > int.MaxValue)
        {
            throw new ApplicationValidationException("La pagina solicitada excede el maximo permitido.");
        }

        return new NormalizedPagination((int)skippedRows, pageSize);
    }

    private static int NormalizePage(int? requestedPage)
    {
        if (!requestedPage.HasValue)
        {
            return 1;
        }

        if (requestedPage.Value <= 0)
        {
            throw new ApplicationValidationException("La pagina debe ser mayor a cero.");
        }

        return requestedPage.Value;
    }

    private static int NormalizeLimit(int? requestedLimit, int defaultLimit, int maxLimit)
    {
        if (!requestedLimit.HasValue)
        {
            return defaultLimit;
        }

        if (requestedLimit.Value <= 0)
        {
            throw new ApplicationValidationException("El tamano de pagina debe ser mayor a cero.");
        }

        return Math.Min(requestedLimit.Value, maxLimit);
    }

    private static int CalculateMinutes(DateOnly fecha, TimeOnly horaEntrada, TimeOnly horaSalida)
    {
        var start = fecha.ToDateTime(horaEntrada);
        var end = fecha.ToDateTime(horaSalida);
        if (end <= start)
        {
            end = end.AddDays(1);
        }

        return (int)(end - start).TotalMinutes;
    }

    private static void ValidateReason(string? reason, string message)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ApplicationValidationException(message);
        }
    }

    private static bool HadAnyApprovalOrResolution(SolicitudHoraExtra solicitud)
    {
        return solicitud.JefeSectorAprobadorId.HasValue ||
            solicitud.UsuarioRrhhAprobadorId.HasValue ||
            solicitud.EstadoAprobacionJefeSector != EstadoAprobacionJefeSector.Pendiente ||
            solicitud.EstadoAprobacionRrhh != EstadoAprobacionRrhh.Pendiente ||
            solicitud.Estado is EstadoSolicitudHoraExtra.Aprobada or EstadoSolicitudHoraExtra.Rechazada;
    }

    private static bool IsPendingBossApproval(SolicitudHoraExtra solicitud)
    {
        return solicitud.Estado == EstadoSolicitudHoraExtra.PendienteAprobacionJefeSector &&
            solicitud.EstadoAprobacionJefeSector == EstadoAprobacionJefeSector.Pendiente &&
            !solicitud.JefeSectorAprobadorId.HasValue;
    }

    private static bool IsPendingRrhhApproval(SolicitudHoraExtra solicitud)
    {
        return solicitud.Estado is (EstadoSolicitudHoraExtra.PendienteAprobacionJefeSector or EstadoSolicitudHoraExtra.PendienteAprobacionRrhh) &&
            solicitud.EstadoAprobacionJefeSector == EstadoAprobacionJefeSector.Aprobada &&
            solicitud.EstadoAprobacionRrhh == EstadoAprobacionRrhh.Pendiente &&
            !solicitud.UsuarioRrhhAprobadorId.HasValue;
    }

    private static void EnsureCanResolveRrhhApproval(SolicitudHoraExtra solicitud)
    {
        if (solicitud.EstadoAprobacionJefeSector != EstadoAprobacionJefeSector.Aprobada)
        {
            throw new BusinessRuleException("Recursos Humanos solo puede actuar despues de la aprobacion del jefe de sector.");
        }

        if (!IsPendingRrhhApproval(solicitud))
        {
            throw new BusinessRuleException("La solicitud no esta pendiente de aprobacion de Recursos Humanos.");
        }
    }

    private static void EnsureNotCancelledForDecision(SolicitudHoraExtra solicitud, bool approved)
    {
        if (solicitud.Estado != EstadoSolicitudHoraExtra.Cancelada)
        {
            return;
        }

        var action = approved ? "aprobar" : "rechazar";
        throw new BusinessRuleException($"No se puede {action} una solicitud cancelada.");
    }

    private static void EnsureAdmin(SolicitudHoraExtraActor actor)
    {
        if (!actor.EsAdministrador)
        {
            throw new UnauthorizedAccessException("Se requiere rol Administrador.");
        }
    }

    private static void EnsureBoss(SolicitudHoraExtraActor actor)
    {
        if (!actor.EsJefeSector)
        {
            throw new UnauthorizedAccessException("Se requiere rol Jefe.");
        }
    }

    private static void EnsureRrhhOrAdmin(SolicitudHoraExtraActor actor)
    {
        if (!actor.EsRecursosHumanos && !actor.EsAdministrador)
        {
            throw new UnauthorizedAccessException("Se requiere rol RecursosHumanos o Administrador.");
        }
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private sealed record NormalizedPagination(int RegistrosOmitidos, int MaxRegistros);
}
