using System.Security.Claims;
using Application.Common.Security;
using Application.SolicitudesUsoHorasCompensatorias;
using Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TemplateAPI.Security;

namespace TemplateAPI.Controllers;

[ApiController]
[Authorize]
[Route("api/solicitudes-uso-horas-compensatorias")]
public sealed class SolicitudesUsoHorasCompensatoriasController : ControllerBase
{
    private readonly ISolicitudUsoHorasCompensatoriasService _solicitudes;

    public SolicitudesUsoHorasCompensatoriasController(ISolicitudUsoHorasCompensatoriasService solicitudes)
    {
        _solicitudes = solicitudes;
    }

    /// <summary>
    /// Crea una solicitud de uso de horas compensatorias para el usuario autenticado.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<SolicitudUsoHorasCompensatoriasDetailsDto>> CreateOwn(CreateSolicitudUsoHorasCompensatoriasRequest request, CancellationToken cancellationToken)
    {
        var solicitud = await _solicitudes.CreateOwnAsync(request, GetActor(), cancellationToken);
        return CreatedAtAction(nameof(GetMineById), new { id = solicitud.Id }, solicitud);
    }

    /// <summary>
    /// Lista las solicitudes de uso de horas compensatorias del usuario autenticado.
    /// </summary>
    [HttpGet("mis")]
    public async Task<ActionResult<IReadOnlyCollection<SolicitudUsoHorasCompensatoriasListItemDto>>> ListMine(
        [FromQuery] DateOnly? fechaDesde,
        [FromQuery] DateOnly? fechaHasta,
        [FromQuery] EstadoSolicitudUsoHorasCompensatorias? estado,
        CancellationToken cancellationToken)
    {
        var filter = new SolicitudUsoHorasCompensatoriasEmpleadoFilter(fechaDesde, fechaHasta, estado);
        return Ok(await _solicitudes.ListMineAsync(filter, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Obtiene una solicitud propia de uso de horas compensatorias por identificador.
    /// </summary>
    [HttpGet("mis/{id:int}")]
    public async Task<ActionResult<SolicitudUsoHorasCompensatoriasDetailsDto>> GetMineById(int id, CancellationToken cancellationToken)
    {
        return Ok(await _solicitudes.GetMineByIdAsync(id, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Cancela una solicitud propia de uso de horas compensatorias.
    /// </summary>
    [HttpPost("mis/{id:int}/cancelar")]
    public async Task<IActionResult> CancelMine(int id, CancelSolicitudUsoHorasCompensatoriasRequest request, CancellationToken cancellationToken)
    {
        await _solicitudes.CancelMineAsync(id, request, GetActor(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Lista solicitudes de uso de horas compensatorias pendientes para el jefe de sector.
    /// </summary>
    [Authorize(Roles = RoleNames.Jefe)]
    [HttpGet("jefe-sector/pendientes")]
    public async Task<ActionResult<IReadOnlyCollection<SolicitudUsoHorasCompensatoriasListItemDto>>> ListPendingForBoss(
        [FromQuery] int? empleadoId,
        [FromQuery] string? legajo,
        [FromQuery] int? sectorId,
        [FromQuery] DateOnly? fecha,
        CancellationToken cancellationToken)
    {
        var filter = new SolicitudUsoHorasCompensatoriasJefeFilter(empleadoId, legajo, sectorId, fecha);
        return Ok(await _solicitudes.ListPendingForBossAsync(filter, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Aprueba una solicitud de uso de horas compensatorias como jefe de sector.
    /// </summary>
    [Authorize(Roles = RoleNames.Jefe)]
    [HttpPost("jefe-sector/{id:int}/aprobar")]
    public async Task<IActionResult> ApproveAsBoss(int id, CancellationToken cancellationToken)
    {
        await _solicitudes.ApproveAsBossAsync(id, GetActor(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Rechaza una solicitud de uso de horas compensatorias como jefe de sector.
    /// </summary>
    [Authorize(Roles = RoleNames.Jefe)]
    [HttpPost("jefe-sector/{id:int}/rechazar")]
    public async Task<IActionResult> RejectAsBoss(int id, RechazarSolicitudUsoHorasCompensatoriasRequest request, CancellationToken cancellationToken)
    {
        await _solicitudes.RejectAsBossAsync(id, request, GetActor(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Marca una solicitud aprobada de uso de horas compensatorias como utilizada.
    /// </summary>
    [Authorize(Roles = RoleNames.Jefe)]
    [HttpPost("jefe-sector/{id:int}/utilizar")]
    public async Task<IActionResult> MarkAsUsed(int id, CancellationToken cancellationToken)
    {
        await _solicitudes.MarkAsUsedAsync(id, GetActor(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Lista solicitudes de uso de horas compensatorias para gestion de RRHH.
    /// </summary>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpGet("rrhh")]
    public async Task<ActionResult<IReadOnlyCollection<SolicitudUsoHorasCompensatoriasListItemDto>>> ListAll(
        [FromQuery] int? empleadoId,
        [FromQuery] string? legajo,
        [FromQuery] int? sectorId,
        [FromQuery] DateOnly? fechaDesde,
        [FromQuery] DateOnly? fechaHasta,
        [FromQuery] EstadoSolicitudUsoHorasCompensatorias? estado,
        CancellationToken cancellationToken)
    {
        var filter = new SolicitudUsoHorasCompensatoriasAdminFilter(empleadoId, legajo, sectorId, fechaDesde, fechaHasta, estado);
        return Ok(await _solicitudes.ListAllAsync(filter, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Crea una solicitud de uso de horas compensatorias para un empleado.
    /// </summary>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpPost("rrhh")]
    public async Task<ActionResult<SolicitudUsoHorasCompensatoriasDetailsDto>> CreateForEmployee(CreateSolicitudUsoHorasCompensatoriasAdminRequest request, CancellationToken cancellationToken)
    {
        var solicitud = await _solicitudes.CreateForEmployeeAsync(request, GetActor(), cancellationToken);
        return CreatedAtAction(nameof(GetByIdForManagement), new { id = solicitud.Id }, solicitud);
    }

    /// <summary>
    /// Obtiene una solicitud de uso de horas compensatorias para gestion de RRHH.
    /// </summary>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpGet("rrhh/{id:int}")]
    public async Task<ActionResult<SolicitudUsoHorasCompensatoriasDetailsDto>> GetByIdForManagement(int id, CancellationToken cancellationToken)
    {
        return Ok(await _solicitudes.GetByIdForManagementAsync(id, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Obtiene una solicitud de uso de horas compensatorias por identificador como administrador.
    /// </summary>
    [Authorize(Roles = RoleNames.Administrador)]
    [HttpGet("admin/{id:int}")]
    public async Task<ActionResult<SolicitudUsoHorasCompensatoriasDetailsDto>> GetByIdForAdmin(int id, CancellationToken cancellationToken)
    {
        return Ok(await _solicitudes.GetByIdForManagementAsync(id, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Aprueba una solicitud de uso de horas compensatorias desde gestion de RRHH.
    /// </summary>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpPost("rrhh/{id:int}/aprobar")]
    public async Task<IActionResult> ApproveAsManagement(int id, CancellationToken cancellationToken)
    {
        await _solicitudes.ApproveAsManagementAsync(id, GetActor(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Rechaza una solicitud de uso de horas compensatorias desde gestion de RRHH.
    /// </summary>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpPost("rrhh/{id:int}/rechazar")]
    public async Task<IActionResult> RejectAsManagement(int id, RechazarSolicitudUsoHorasCompensatoriasRequest request, CancellationToken cancellationToken)
    {
        await _solicitudes.RejectAsManagementAsync(id, request, GetActor(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Cancela una solicitud de uso de horas compensatorias desde gestion de RRHH.
    /// </summary>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpPost("rrhh/{id:int}/cancelar")]
    public async Task<IActionResult> CancelAsManagement(int id, CancelSolicitudUsoHorasCompensatoriasRequest request, CancellationToken cancellationToken)
    {
        await _solicitudes.CancelAsManagementAsync(id, request, GetActor(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Obtiene el movimiento de banco asociado a una solicitud de uso de horas compensatorias.
    /// </summary>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpGet("rrhh/{id:int}/movimiento")]
    public async Task<ActionResult<BancoMovimientoUsoHorasCompensatoriasDto>> GetMovimiento(int id, CancellationToken cancellationToken)
    {
        return Ok(await _solicitudes.GetMovimientoAsync(id, GetActor(), cancellationToken));
    }

    private SolicitudUsoHorasCompensatoriasActor GetActor()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userId, out var id))
        {
            throw new UnauthorizedAccessException("Usuario autenticado invalido.");
        }

        return new SolicitudUsoHorasCompensatoriasActor(
            id,
            User.IsInRole(RoleNames.Administrador),
            User.IsInRole(RoleNames.Jefe),
            User.IsInRole(RoleNames.RecursosHumanos),
            HttpAuditoriaContextAccessor.GetIpv4(HttpContext),
            Request.Headers.TryGetValue("User-Agent", out var userAgent) ? userAgent.ToString() : null);
    }
}
