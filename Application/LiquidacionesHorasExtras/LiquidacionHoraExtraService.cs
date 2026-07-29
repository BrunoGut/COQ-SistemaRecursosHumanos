using Application.Common.Contracts;
using Application.Common.Exceptions;
using Application.Notificaciones;
using Application.Reportes;
using Domain.Entities;
using Domain.Enums;

namespace Application.LiquidacionesHorasExtras;

internal sealed class LiquidacionHoraExtraService : ILiquidacionHoraExtraService
{
    private readonly ILiquidacionHoraExtraCommands _commands;
    private readonly INotificacionCommands _notificacionCommands;
    private readonly ILiquidacionHoraExtraQueries _queries;
    private readonly ISolicitudHoraExtraQueries _solicitudHoraExtraQueries;

    public LiquidacionHoraExtraService(
        ILiquidacionHoraExtraQueries queries,
        ILiquidacionHoraExtraCommands commands,
        ISolicitudHoraExtraQueries solicitudHoraExtraQueries,
        INotificacionCommands notificacionCommands)
    {
        _queries = queries;
        _commands = commands;
        _solicitudHoraExtraQueries = solicitudHoraExtraQueries;
        _notificacionCommands = notificacionCommands;
    }

    public async Task<IReadOnlyCollection<SolicitudPendienteLiquidacionHoraExtraDto>> ListSolicitudesPendientesAsync(SolicitudPendienteLiquidacionHoraExtraFilter filter, LiquidacionHoraExtraActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        return await _queries.ListSolicitudesPendientesAsync(filter, cancellationToken);
    }

    public async Task<LiquidacionHoraExtraDetailsDto> CreateAsync(CreateLiquidacionHoraExtraRequest request, LiquidacionHoraExtraActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        ValidatePeriodo(request.Periodo);

        var solicitud = await GetSolicitudValidForLiquidacionAsync(request.SolicitudHoraExtraId, actor, cancellationToken);
        await EnsureNoActiveLiquidacionAsync(solicitud.Id, cancellationToken);

        var utcNow = DateTime.UtcNow;
        var liquidacion = new LiquidacionHoraExtra
        {
            SolicitudHoraExtraId = solicitud.Id,
            EmpleadoId = solicitud.EmpleadoId,
            Periodo = request.Periodo.Trim(),
            CantidadMinutos = GetMinutesToLiquidate(solicitud),
            Estado = EstadoLiquidacionHoraExtra.Pendiente,
            Observaciones = NormalizeOptional(request.Observaciones),
            FechaCreacion = utcNow,
            CreadoPorUsuarioId = actor.UsuarioId
        };

        await _commands.AddAsync(liquidacion, cancellationToken);
        return await GetDetailsOrThrowAsync(liquidacion.Id, cancellationToken);
    }

    public async Task<LiquidacionHoraExtraDetailsDto> ProcessAsync(int id, ProcesarLiquidacionHoraExtraRequest request, LiquidacionHoraExtraActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        ValidatePeriodo(request.Periodo);

        var liquidacion = await GetEntityOrThrowAsync(id, cancellationToken);
        await EnsureActorIsNotEmployeeAsync(liquidacion.SolicitudHoraExtraId, actor, cancellationToken);

        if (liquidacion.Estado != EstadoLiquidacionHoraExtra.Pendiente)
        {
            throw new BusinessRuleException("Solo una liquidacion pendiente puede procesarse.");
        }

        var utcNow = DateTime.UtcNow;
        liquidacion.Estado = EstadoLiquidacionHoraExtra.Procesada;
        liquidacion.Periodo = request.Periodo.Trim();
        liquidacion.FechaProcesamiento = utcNow;
        liquidacion.ProcesadoPorUsuarioId = actor.UsuarioId;
        liquidacion.Observaciones = NormalizeOptional(request.Observaciones);

        await _commands.UpdateAsync(liquidacion, cancellationToken);
        await NotifyLiquidacionProcesadaAsync(liquidacion, utcNow, cancellationToken);
        return await GetDetailsOrThrowAsync(liquidacion.Id, cancellationToken);
    }

    public async Task<IReadOnlyCollection<LiquidacionHoraExtraDetailsDto>> ProcessManyAsync(ProcesarLiquidacionesHorasExtrasRequest request, LiquidacionHoraExtraActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        ValidatePeriodo(request.Periodo);

        if (request.SolicitudHoraExtraIds.Count == 0)
        {
            throw new ApplicationValidationException("Debe seleccionar al menos una solicitud.");
        }

        var solicitudIds = request.SolicitudHoraExtraIds.Distinct().ToList();
        if (solicitudIds.Count != request.SolicitudHoraExtraIds.Count)
        {
            throw new ApplicationValidationException("La lista contiene solicitudes repetidas.");
        }

        var utcNow = DateTime.UtcNow;
        var liquidaciones = new List<LiquidacionHoraExtra>();

        foreach (var solicitudId in solicitudIds)
        {
            var solicitud = await GetSolicitudValidForLiquidacionAsync(solicitudId, actor, cancellationToken);
            var active = await _queries.GetActiveBySolicitudHoraExtraAsync(solicitud.Id, cancellationToken);

            if (active is not null && active.Estado != EstadoLiquidacionHoraExtra.Pendiente)
            {
                throw new ConflictException($"La solicitud {solicitud.Id} ya tiene una liquidacion activa procesada.");
            }

            if (active is null)
            {
                liquidaciones.Add(new LiquidacionHoraExtra
                {
                    SolicitudHoraExtraId = solicitud.Id,
                    EmpleadoId = solicitud.EmpleadoId,
                    Periodo = request.Periodo.Trim(),
                    CantidadMinutos = GetMinutesToLiquidate(solicitud),
                    Estado = EstadoLiquidacionHoraExtra.Procesada,
                    FechaProcesamiento = utcNow,
                    ProcesadoPorUsuarioId = actor.UsuarioId,
                    Observaciones = NormalizeOptional(request.Observaciones),
                    FechaCreacion = utcNow,
                    CreadoPorUsuarioId = actor.UsuarioId
                });
            }
            else
            {
                active.Estado = EstadoLiquidacionHoraExtra.Procesada;
                active.Periodo = request.Periodo.Trim();
                active.CantidadMinutos = GetMinutesToLiquidate(solicitud);
                active.FechaProcesamiento = utcNow;
                active.ProcesadoPorUsuarioId = actor.UsuarioId;
                active.Observaciones = NormalizeOptional(request.Observaciones);
                liquidaciones.Add(active);
            }
        }

        await _commands.UpsertRangeAsync(liquidaciones, cancellationToken);
        foreach (var liquidacion in liquidaciones)
        {
            await NotifyLiquidacionProcesadaAsync(liquidacion, utcNow, cancellationToken);
        }

        var details = new List<LiquidacionHoraExtraDetailsDto>();
        foreach (var liquidacion in liquidaciones)
        {
            details.Add(await GetDetailsOrThrowAsync(liquidacion.Id, cancellationToken));
        }

        return details;
    }

    public async Task<IReadOnlyCollection<LiquidacionHoraExtraListItemDto>> ListAsync(LiquidacionHoraExtraFilter filter, LiquidacionHoraExtraActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        return await _queries.ListAsync(filter, cancellationToken);
    }

    public async Task<LiquidacionHoraExtraDetailsDto> GetByIdAsync(int id, LiquidacionHoraExtraActor actor, CancellationToken cancellationToken)
    {
        var liquidacion = await GetDetailsOrThrowAsync(id, cancellationToken);
        if (!actor.EsAdministrador && !actor.EsRecursosHumanos && liquidacion.EmpleadoId != actor.UsuarioId)
        {
            throw new UnauthorizedAccessException("No puede consultar esta liquidacion.");
        }

        return liquidacion;
    }

    public async Task AnularAsync(int id, AnularLiquidacionHoraExtraRequest request, LiquidacionHoraExtraActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        ValidateReason(request.Motivo, "Debe indicar el motivo de anulacion.");

        var liquidacion = await GetEntityOrThrowAsync(id, cancellationToken);
        await EnsureActorIsNotEmployeeAsync(liquidacion.SolicitudHoraExtraId, actor, cancellationToken);

        if (liquidacion.Estado == EstadoLiquidacionHoraExtra.Anulada)
        {
            throw new BusinessRuleException("La liquidacion ya se encuentra anulada.");
        }

        var utcNow = DateTime.UtcNow;
        liquidacion.Estado = EstadoLiquidacionHoraExtra.Anulada;
        liquidacion.FechaAnulacion = utcNow;
        liquidacion.AnuladoPorUsuarioId = actor.UsuarioId;
        liquidacion.MotivoAnulacion = request.Motivo.Trim();

        await _commands.UpdateAsync(liquidacion, cancellationToken);
        await NotifyLiquidacionAnuladaAsync(liquidacion, utcNow, cancellationToken);
    }

    //public async Task<ReporteArchivoDto> ExportAsync(LiquidacionHoraExtraExportFilter filter, LiquidacionHoraExtraActor actor, CancellationToken cancellationToken)
    //{
    //    EnsureRrhhOrAdmin(actor);
    //    ValidatePeriodo(filter.Periodo);
    //    var liquidaciones = await _queries.ExportAsync(filter, cancellationToken);
    //    return ReporteExportador.CreateLiquidacionesExcel(liquidaciones, filter);
    //}

    public async Task<IReadOnlyCollection<LiquidacionHoraExtraListItemDto>> ListMineAsync(LiquidacionHoraExtraEmpleadoFilter filter, LiquidacionHoraExtraActor actor, CancellationToken cancellationToken)
    {
        return await _queries.ListMineAsync(actor.UsuarioId, filter, cancellationToken);
    }

    private Task NotifyLiquidacionProcesadaAsync(LiquidacionHoraExtra liquidacion, DateTime utcNow, CancellationToken cancellationToken)
    {
        return NotifyAsync(
            [liquidacion.EmpleadoId],
            TipoNotificacion.LiquidacionProcesada,
            "Liquidacion de hora extra procesada",
            $"Se proceso una liquidacion de horas extras para el periodo {liquidacion.Periodo}.",
            nameof(LiquidacionHoraExtra),
            liquidacion.Id,
            utcNow,
            cancellationToken);
    }

    private Task NotifyLiquidacionAnuladaAsync(LiquidacionHoraExtra liquidacion, DateTime utcNow, CancellationToken cancellationToken)
    {
        return NotifyAsync(
            [liquidacion.EmpleadoId],
            TipoNotificacion.LiquidacionAnulada,
            "Liquidacion de hora extra anulada",
            $"Se anulo una liquidacion de horas extras del periodo {liquidacion.Periodo}.",
            nameof(LiquidacionHoraExtra),
            liquidacion.Id,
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

    private async Task<SolicitudHoraExtra> GetSolicitudValidForLiquidacionAsync(int solicitudHoraExtraId, LiquidacionHoraExtraActor actor, CancellationToken cancellationToken)
    {
        var solicitud = await _solicitudHoraExtraQueries.GetByIdAsync(solicitudHoraExtraId, cancellationToken)
            ?? throw new NotFoundException("Solicitud de hora extra no encontrada.");

        if (!actor.EsAdministrador && !actor.EsRecursosHumanos && solicitud.EmpleadoId == actor.UsuarioId)
        {
            throw new BusinessRuleException("Un empleado no puede procesar su propia liquidacion.");
        }

        if (solicitud.TipoCompensacion != TipoCompensacionHoraExtra.Paga)
        {
            throw new BusinessRuleException("Solo las solicitudes de tipo paga pueden liquidarse.");
        }

        if (solicitud.Estado != EstadoSolicitudHoraExtra.Cumplida)
        {
            throw new BusinessRuleException("La solicitud debe estar cumplida para liquidarse.");
        }

        return solicitud;
    }

    private async Task EnsureActorIsNotEmployeeAsync(int solicitudHoraExtraId, LiquidacionHoraExtraActor actor, CancellationToken cancellationToken)
    {
        var solicitud = await _solicitudHoraExtraQueries.GetByIdAsync(solicitudHoraExtraId, cancellationToken)
            ?? throw new NotFoundException("Solicitud de hora extra no encontrada.");

        if (!actor.EsAdministrador && !actor.EsRecursosHumanos && solicitud.EmpleadoId == actor.UsuarioId)
        {
            throw new BusinessRuleException("Un empleado no puede procesar su propia liquidacion.");
        }
    }

    private async Task EnsureNoActiveLiquidacionAsync(int solicitudHoraExtraId, CancellationToken cancellationToken)
    {
        if (await _queries.GetActiveBySolicitudHoraExtraAsync(solicitudHoraExtraId, cancellationToken) is not null)
        {
            throw new ConflictException("La solicitud ya tiene una liquidacion activa.");
        }
    }

    private async Task<LiquidacionHoraExtra> GetEntityOrThrowAsync(int id, CancellationToken cancellationToken)
    {
        return await _queries.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Liquidacion de hora extra no encontrada.");
    }

    private async Task<LiquidacionHoraExtraDetailsDto> GetDetailsOrThrowAsync(int id, CancellationToken cancellationToken)
    {
        return await _queries.GetDetailsAsync(id, cancellationToken)
            ?? throw new NotFoundException("Liquidacion de hora extra no encontrada.");
    }

    private static int GetMinutesToLiquidate(SolicitudHoraExtra solicitud)
    {
        return solicitud.CantidadMinutosReal ?? solicitud.CantidadMinutos;
    }

    private static void EnsureRrhhOrAdmin(LiquidacionHoraExtraActor actor)
    {
        if (!actor.EsRecursosHumanos && !actor.EsAdministrador)
        {
            throw new UnauthorizedAccessException("Se requiere rol RecursosHumanos o Administrador.");
        }
    }

    private static void ValidatePeriodo(string? periodo)
    {
        if (string.IsNullOrWhiteSpace(periodo))
        {
            throw new ApplicationValidationException("Debe indicar el periodo.");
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

    public Task<ReporteArchivoDto> ExportAsync(LiquidacionHoraExtraExportFilter filter, LiquidacionHoraExtraActor actor, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
}
