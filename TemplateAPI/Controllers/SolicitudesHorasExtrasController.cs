using System.Security.Claims;
using Application.Common.Security;
using Application.SolicitudesHorasExtras;
using Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TemplateAPI.Controllers;

[ApiController]
[Authorize]
[Route("api/solicitudes-horas-extras")]
public sealed class SolicitudesHorasExtrasController : ControllerBase
{
    private readonly ISolicitudHoraExtraService _solicitudes;

    public SolicitudesHorasExtrasController(ISolicitudHoraExtraService solicitudes)
    {
        _solicitudes = solicitudes;
    }

    /// <summary>
    /// Crea una solicitud de horas extras para el usuario autenticado.
    /// </summary>
    /// <remarks>
    /// Registra una nueva solicitud propia con los datos de fecha, horario y compensacion informados.
    /// </remarks>
    [HttpPost]
    public async Task<ActionResult<SolicitudHoraExtraDetailsDto>> CreateOwn(CreateSolicitudHoraExtraRequest request, CancellationToken cancellationToken)
    {
        var solicitud = await _solicitudes.CreateOwnAsync(request, GetActor(), cancellationToken);
        return CreatedAtAction(nameof(GetMineById), new { id = solicitud.Id }, solicitud);
    }

    /// <summary>
    /// Lista las solicitudes de horas extras del usuario autenticado.
    /// </summary>
    /// <remarks>
    /// Devuelve las solicitudes propias y permite filtrarlas por fechas, estado, tipo de compensacion, sector y estados de aprobacion.
    /// </remarks>
    [HttpGet("mis")]
    public async Task<ActionResult<IReadOnlyCollection<SolicitudHoraExtraListItemDto>>> ListMine(
        [FromQuery] DateOnly? fechaDesde,
        [FromQuery] DateOnly? fechaHasta,
        [FromQuery] EstadoSolicitudHoraExtra? estado,
        [FromQuery] TipoCompensacionHoraExtra? tipoCompensacion,
        [FromQuery] int? sectorId,
        [FromQuery] EstadoAprobacionJefeSector? estadoAprobacionJefeSector,
        [FromQuery] EstadoAprobacionRrhh? estadoAprobacionRrhh,
        CancellationToken cancellationToken)
    {
        var filter = new SolicitudHoraExtraEmpleadoFilter(fechaDesde, fechaHasta, estado, tipoCompensacion, sectorId, estadoAprobacionJefeSector, estadoAprobacionRrhh);
        return Ok(await _solicitudes.ListMineAsync(filter, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Obtiene una solicitud propia por identificador.
    /// </summary>
    /// <remarks>
    /// Devuelve el detalle de una solicitud de horas extras perteneciente al usuario autenticado.
    /// </remarks>
    [HttpGet("mis/{id:int}")]
    public async Task<ActionResult<SolicitudHoraExtraDetailsDto>> GetMineById(int id, CancellationToken cancellationToken)
    {
        return Ok(await _solicitudes.GetMineByIdAsync(id, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Actualiza una solicitud propia.
    /// </summary>
    /// <remarks>
    /// Modifica los datos editables de una solicitud de horas extras perteneciente al usuario autenticado.
    /// </remarks>
    [HttpPut("mis/{id:int}")]
    public async Task<ActionResult<SolicitudHoraExtraDetailsDto>> UpdateMine(int id, UpdateSolicitudHoraExtraRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _solicitudes.UpdateMineAsync(id, request, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Cancela una solicitud propia.
    /// </summary>
    /// <remarks>
    /// Registra la cancelacion de una solicitud de horas extras del usuario autenticado.
    /// </remarks>
    [HttpPost("mis/{id:int}/cancelar")]
    public async Task<IActionResult> CancelMine(int id, CancelSolicitudHoraExtraRequest request, CancellationToken cancellationToken)
    {
        await _solicitudes.CancelMineAsync(id, request, GetActor(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Lista solicitudes pendientes de aprobacion del jefe de sector.
    /// </summary>
    /// <remarks>
    /// Devuelve las solicitudes que requieren revision del jefe y permite filtrarlas por empleado, legajo, fecha, sector y tipo de compensacion.
    /// </remarks>
    [Authorize(Roles = RoleNames.Jefe)]
    [HttpGet("jefe-sector/pendientes")]
    public async Task<ActionResult<IReadOnlyCollection<SolicitudHoraExtraListItemDto>>> ListPendingForBoss(
        [FromQuery] int? empleadoId,
        [FromQuery] string? legajo,
        [FromQuery] DateOnly? fecha,
        [FromQuery] int? sectorId,
        [FromQuery] TipoCompensacionHoraExtra? tipoCompensacion,
        CancellationToken cancellationToken)
    {
        var filter = new SolicitudHoraExtraJefeSectorFilter(empleadoId, legajo, fecha, sectorId, tipoCompensacion);
        return Ok(await _solicitudes.ListPendingForBossAsync(filter, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Lista solicitudes aprobadas visibles para el jefe de sector.
    /// </summary>
    /// <remarks>
    /// Devuelve las solicitudes en estado aprobado pertenecientes a empleados asignados al jefe autenticado.
    /// </remarks>
    [Authorize(Roles = RoleNames.Jefe)]
    [HttpGet("jefe-sector/aprobadas")]
    public async Task<ActionResult<IReadOnlyCollection<SolicitudHoraExtraListItemDto>>> ListApprovedForBoss(
        [FromQuery] int? empleadoId,
        [FromQuery] string? legajo,
        [FromQuery] DateOnly? fecha,
        [FromQuery] int? sectorId,
        [FromQuery] TipoCompensacionHoraExtra? tipoCompensacion,
        CancellationToken cancellationToken)
    {
        var filter = new SolicitudHoraExtraJefeSectorFilter(empleadoId, legajo, fecha, sectorId, tipoCompensacion);
        return Ok(await _solicitudes.ListApprovedForBossAsync(filter, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Obtiene una solicitud para revision del jefe de sector.
    /// </summary>
    /// <remarks>
    /// Devuelve el detalle de una solicitud visible para el jefe de sector autenticado.
    /// </remarks>
    [Authorize(Roles = RoleNames.Jefe)]
    [HttpGet("jefe-sector/{id:int}")]
    public async Task<ActionResult<SolicitudHoraExtraDetailsDto>> GetForBoss(int id, CancellationToken cancellationToken)
    {
        return Ok(await _solicitudes.GetForBossAsync(id, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Aprueba una solicitud como jefe de sector.
    /// </summary>
    /// <remarks>
    /// Registra la aprobacion del jefe de sector sobre una solicitud pendiente. No permite aprobar solicitudes canceladas.
    /// </remarks>
    [Authorize(Roles = RoleNames.Jefe)]
    [HttpPost("jefe-sector/{id:int}/aprobar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ApproveAsBoss(int id, CancellationToken cancellationToken)
    {
        await _solicitudes.ApproveAsBossAsync(id, GetActor(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Rechaza una solicitud como jefe de sector.
    /// </summary>
    /// <remarks>
    /// Registra el rechazo del jefe de sector junto con el motivo indicado.
    /// </remarks>
    [Authorize(Roles = RoleNames.Jefe)]
    [HttpPost("jefe-sector/{id:int}/rechazar")]
    public async Task<IActionResult> RejectAsBoss(int id, RechazarSolicitudHoraExtraRequest request, CancellationToken cancellationToken)
    {
        await _solicitudes.RejectAsBossAsync(id, request, GetActor(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Marca una solicitud como cumplida por el jefe de sector.
    /// </summary>
    /// <remarks>
    /// Registra el cumplimiento de una solicitud aprobada desde la vista del jefe de sector.
    /// </remarks>
    [Authorize(Roles = RoleNames.Jefe)]
    [HttpPost("jefe-sector/{id:int}/cumplir")]
    public async Task<IActionResult> MarkFulfilledAsBoss(int id, MarcarSolicitudHoraExtraCumplidaRequest request, CancellationToken cancellationToken)
    {
        await _solicitudes.MarkFulfilledAsBossAsync(id, request, GetActor(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Lista solicitudes pendientes de aprobacion de Recursos Humanos.
    /// </summary>
    /// <remarks>
    /// Devuelve las solicitudes que requieren revision de RRHH y permite filtrarlas por empleado, sector, jefe aprobador, fecha y compensacion.
    /// </remarks>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpGet("rrhh/pendientes")]
    public async Task<ActionResult<IReadOnlyCollection<SolicitudHoraExtraListItemDto>>> ListPendingForRrhh(
        [FromQuery] int? empleadoId,
        [FromQuery] string? legajo,
        [FromQuery] int? sectorId,
        [FromQuery] int? jefeSectorAprobadorId,
        [FromQuery] DateOnly? fecha,
        [FromQuery] TipoCompensacionHoraExtra? tipoCompensacion,
        [FromQuery] DateOnly? fechaAprobacionJefeSector,
        CancellationToken cancellationToken)
    {
        var filter = new SolicitudHoraExtraRrhhFilter(empleadoId, legajo, sectorId, jefeSectorAprobadorId, fecha, tipoCompensacion, fechaAprobacionJefeSector);
        return Ok(await _solicitudes.ListPendingForRrhhAsync(filter, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Lista solicitudes aprobadas para Recursos Humanos.
    /// </summary>
    /// <remarks>
    /// Devuelve las solicitudes en estado aprobado y permite filtrarlas por empleado, sector, jefe aprobador, fecha y compensacion.
    /// </remarks>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpGet("rrhh/aprobadas")]
    public async Task<ActionResult<IReadOnlyCollection<SolicitudHoraExtraListItemDto>>> ListApprovedForRrhh(
        [FromQuery] int? empleadoId,
        [FromQuery] string? legajo,
        [FromQuery] int? sectorId,
        [FromQuery] int? jefeSectorAprobadorId,
        [FromQuery] DateOnly? fecha,
        [FromQuery] TipoCompensacionHoraExtra? tipoCompensacion,
        [FromQuery] DateOnly? fechaAprobacionJefeSector,
        CancellationToken cancellationToken)
    {
        var filter = new SolicitudHoraExtraRrhhFilter(empleadoId, legajo, sectorId, jefeSectorAprobadorId, fecha, tipoCompensacion, fechaAprobacionJefeSector);
        return Ok(await _solicitudes.ListApprovedForRrhhAsync(filter, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Obtiene una solicitud para revision de Recursos Humanos.
    /// </summary>
    /// <remarks>
    /// Devuelve el detalle de una solicitud visible para el usuario de RRHH autenticado.
    /// </remarks>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpGet("rrhh/{id:int}")]
    public async Task<ActionResult<SolicitudHoraExtraDetailsDto>> GetForRrhh(int id, CancellationToken cancellationToken)
    {
        return Ok(await _solicitudes.GetForRrhhAsync(id, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Aprueba una solicitud como Recursos Humanos.
    /// </summary>
    /// <remarks>
    /// Registra la aprobacion de RRHH sobre una solicitud pendiente. No permite aprobar solicitudes canceladas.
    /// </remarks>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpPost("rrhh/{id:int}/aprobar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ApproveAsRrhh(int id, CancellationToken cancellationToken)
    {
        await _solicitudes.ApproveAsRrhhAsync(id, GetActor(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Rechaza una solicitud como Recursos Humanos.
    /// </summary>
    /// <remarks>
    /// Registra el rechazo de RRHH junto con el motivo indicado.
    /// </remarks>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpPost("rrhh/{id:int}/rechazar")]
    public async Task<IActionResult> RejectAsRrhh(int id, RechazarSolicitudHoraExtraRequest request, CancellationToken cancellationToken)
    {
        await _solicitudes.RejectAsRrhhAsync(id, request, GetActor(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Marca una solicitud como cumplida desde Recursos Humanos.
    /// </summary>
    /// <remarks>
    /// Registra el cumplimiento de una solicitud aprobada desde la vista de Recursos Humanos.
    /// </remarks>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpPost("rrhh/{id:int}/cumplir")]
    public async Task<IActionResult> MarkFulfilledAsRrhh(int id, MarcarSolicitudHoraExtraCumplidaRequest request, CancellationToken cancellationToken)
    {
        await _solicitudes.MarkFulfilledAsRrhhAsync(id, request, GetActor(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Cancela una solicitud desde gestion de Recursos Humanos.
    /// </summary>
    /// <remarks>
    /// Registra la cancelacion de una solicitud de horas extras desde la vista de gestion.
    /// </remarks>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpPost("rrhh/{id:int}/cancelar")]
    public async Task<IActionResult> CancelAsRrhh(int id, CancelSolicitudHoraExtraRequest request, CancellationToken cancellationToken)
    {
        await _solicitudes.CancelAsManagementAsync(id, request, GetActor(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Crea una solicitud de horas extras para un empleado.
    /// </summary>
    /// <remarks>
    /// Permite a un administrador registrar una solicitud en nombre de otro empleado.
    /// </remarks>
    [Authorize(Roles = RoleNames.Administrador)]
    [HttpPost("admin")]
    public async Task<ActionResult<SolicitudHoraExtraDetailsDto>> CreateForEmployee(CreateSolicitudHoraExtraAdminRequest request, CancellationToken cancellationToken)
    {
        var solicitud = await _solicitudes.CreateForEmployeeAsync(request, GetActor(), cancellationToken);
        return CreatedAtAction(nameof(GetMineById), new { id = solicitud.Id }, solicitud);
    }

    /// <summary>
    /// Lista todas las solicitudes de horas extras.
    /// </summary>
    /// <remarks>
    /// Devuelve solicitudes para administracion con filtros por empleado, sector, aprobadores, fechas, estados y tipo de compensacion.
    /// </remarks>
    [Authorize(Roles = RoleNames.Administrador)]
    [HttpGet("admin")]
    public async Task<ActionResult<IReadOnlyCollection<SolicitudHoraExtraListItemDto>>> ListAll(
        [FromQuery] int? empleadoId,
        [FromQuery] string? legajo,
        [FromQuery] int? sectorId,
        [FromQuery] int? jefeSectorAprobadorId,
        [FromQuery] int? usuarioRrhhAprobadorId,
        [FromQuery] DateOnly? fecha,
        [FromQuery] EstadoSolicitudHoraExtra? estado,
        [FromQuery] TipoCompensacionHoraExtra? tipoCompensacion,
        [FromQuery] EstadoAprobacionJefeSector? estadoAprobacionJefeSector,
        [FromQuery] EstadoAprobacionRrhh? estadoAprobacionRrhh,
        [FromQuery] DateOnly? fechaSolicitud,
        [FromQuery] DateOnly? fechaAprobacionJefeSector,
        [FromQuery] DateOnly? fechaAprobacionRrhh,
        CancellationToken cancellationToken)
    {
        var filter = new SolicitudHoraExtraAdminFilter(
            empleadoId,
            legajo,
            sectorId,
            jefeSectorAprobadorId,
            usuarioRrhhAprobadorId,
            fecha,
            estado,
            tipoCompensacion,
            estadoAprobacionJefeSector,
            estadoAprobacionRrhh,
            fechaSolicitud,
            fechaAprobacionJefeSector,
            fechaAprobacionRrhh);

        return Ok(await _solicitudes.ListAllAsync(filter, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Obtiene una solicitud de horas extras por identificador como administrador.
    /// </summary>
    /// <remarks>
    /// Devuelve el detalle completo de cualquier solicitud de horas extras para administracion.
    /// </remarks>
    [Authorize(Roles = RoleNames.Administrador)]
    [HttpGet("admin/{id:int}")]
    public async Task<ActionResult<SolicitudHoraExtraDetailsDto>> GetByIdForAdmin(int id, CancellationToken cancellationToken)
    {
        return Ok(await _solicitudes.GetByIdForAdminAsync(id, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Aprueba la instancia pendiente como administrador.
    /// </summary>
    /// <remarks>
    /// Resuelve automaticamente la aprobacion pendiente de jefe de sector o de Recursos Humanos. No permite actuar sobre solicitudes canceladas.
    /// </remarks>
    [Authorize(Roles = RoleNames.Administrador)]
    [HttpPost("admin/{id:int}/aprobar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ApproveAsAdmin(int id, CancellationToken cancellationToken)
    {
        await _solicitudes.ApproveAsAdminAsync(id, GetActor(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Rechaza la instancia pendiente como administrador.
    /// </summary>
    /// <remarks>
    /// Resuelve automaticamente el rechazo pendiente de jefe de sector o de Recursos Humanos. No permite actuar sobre solicitudes canceladas.
    /// </remarks>
    [Authorize(Roles = RoleNames.Administrador)]
    [HttpPost("admin/{id:int}/rechazar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> RejectAsAdmin(int id, RechazarSolicitudHoraExtraRequest request, CancellationToken cancellationToken)
    {
        await _solicitudes.RejectAsAdminAsync(id, request, GetActor(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Resuelve la aprobacion del jefe de sector como administrador.
    /// </summary>
    /// <remarks>
    /// Permite aprobar o rechazar administrativamente la instancia de revision del jefe de sector. No permite aprobar solicitudes canceladas.
    /// </remarks>
    [Authorize(Roles = RoleNames.Administrador)]
    [HttpPost("admin/{id:int}/aprobacion-jefe-sector")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ResolveBossApprovalAsAdmin(int id, ResolverAprobacionSolicitudHoraExtraRequest request, CancellationToken cancellationToken)
    {
        await _solicitudes.ResolveBossApprovalAsAdminAsync(id, request, GetActor(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Resuelve la aprobacion de Recursos Humanos como administrador.
    /// </summary>
    /// <remarks>
    /// Permite aprobar o rechazar administrativamente la instancia de revision de RRHH. No permite aprobar solicitudes canceladas.
    /// </remarks>
    [Authorize(Roles = RoleNames.Administrador)]
    [HttpPost("admin/{id:int}/aprobacion-rrhh")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ResolveRrhhApprovalAsAdmin(int id, ResolverAprobacionSolicitudHoraExtraRequest request, CancellationToken cancellationToken)
    {
        await _solicitudes.ResolveRrhhApprovalAsAdminAsync(id, request, GetActor(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Cancela una solicitud como administrador.
    /// </summary>
    /// <remarks>
    /// Registra la cancelacion administrativa de una solicitud de horas extras.
    /// </remarks>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpPost("admin/{id:int}/cancelar")]
    public async Task<IActionResult> CancelAsAdmin(int id, CancelSolicitudHoraExtraRequest request, CancellationToken cancellationToken)
    {
        await _solicitudes.CancelAsManagementAsync(id, request, GetActor(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Marca una solicitud como cumplida como administrador.
    /// </summary>
    /// <remarks>
    /// Registra administrativamente el cumplimiento de una solicitud aprobada.
    /// </remarks>
    [Authorize(Roles = RoleNames.Administrador)]
    [HttpPost("admin/{id:int}/cumplir")]
    public async Task<IActionResult> MarkFulfilledAsAdmin(int id, MarcarSolicitudHoraExtraCumplidaRequest request, CancellationToken cancellationToken)
    {
        await _solicitudes.MarkFulfilledAsAdminAsync(id, request, GetActor(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Obtiene el historial de una solicitud.
    /// </summary>
    /// <remarks>
    /// Devuelve los cambios y acciones registrados sobre una solicitud de horas extras.
    /// </remarks>
    [HttpGet("{id:int}/historial")]
    public async Task<ActionResult<IReadOnlyCollection<HistorialSolicitudHoraExtraDto>>> GetHistorial(int id, CancellationToken cancellationToken)
    {
        return Ok(await _solicitudes.GetHistorialAsync(id, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Busca registros de historial de solicitudes.
    /// </summary>
    /// <remarks>
    /// Devuelve eventos de historial filtrados por empleado, usuario responsable, fechas, accion y estados.
    /// </remarks>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos},{RoleNames.Jefe}")]
    [HttpGet("historial")]
    public async Task<ActionResult<IReadOnlyCollection<HistorialSolicitudHoraExtraDto>>> SearchHistorial(
        [FromQuery] int? empleadoId,
        [FromQuery] int? realizadoPorUsuarioId,
        [FromQuery] DateOnly? fechaDesde,
        [FromQuery] DateOnly? fechaHasta,
        [FromQuery] AccionHistorialSolicitudHoraExtra? accion,
        [FromQuery] EstadoSolicitudHoraExtra? estadoAnterior,
        [FromQuery] EstadoSolicitudHoraExtra? estadoNuevo,
        [FromQuery] int? limite,
        [FromQuery] int? pagina,
        [FromQuery] int? tamanoPagina,
        CancellationToken cancellationToken)
    {
        var filter = new HistorialSolicitudHoraExtraFilter(empleadoId, realizadoPorUsuarioId, fechaDesde, fechaHasta, accion, estadoAnterior, estadoNuevo);
        var pagination = new HistorialSolicitudHoraExtraPagination(pagina, tamanoPagina, limite);
        return Ok(await _solicitudes.SearchHistorialAsync(filter, pagination, GetActor(), cancellationToken));
    }

    private SolicitudHoraExtraActor GetActor()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userId, out var id))
        {
            throw new UnauthorizedAccessException("Usuario autenticado invalido.");
        }

        return new SolicitudHoraExtraActor(
            id,
            User.IsInRole(RoleNames.Administrador),
            User.IsInRole(RoleNames.Jefe),
            User.IsInRole(RoleNames.RecursosHumanos));
    }
}
