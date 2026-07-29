using System.Security.Claims;
using Application.Notificaciones;
using Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TemplateAPI.Controllers;

[ApiController]
[Authorize]
[Route("api/notificaciones")]
public sealed class NotificacionesController : ControllerBase
{
    private readonly INotificacionService _notificaciones;

    public NotificacionesController(INotificacionService notificaciones)
    {
        _notificaciones = notificaciones;
    }

    /// <summary>
    /// Lista las notificaciones del usuario autenticado.
    /// </summary>
    [HttpGet("mis")]
    public async Task<ActionResult<IReadOnlyCollection<NotificacionListItemDto>>> ListMine(
        [FromQuery] bool? leida,
        [FromQuery] TipoNotificacion? tipo,
        [FromQuery] DateOnly? fechaDesde,
        [FromQuery] DateOnly? fechaHasta,
        [FromQuery] string? entidadRelacionada,
        [FromQuery] int? entidadRelacionadaId,
        CancellationToken cancellationToken)
    {
        var filter = new NotificacionFilter(leida, tipo, fechaDesde, fechaHasta, entidadRelacionada, entidadRelacionadaId);
        return Ok(await _notificaciones.ListMineAsync(filter, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Obtiene la cantidad de notificaciones no leidas del usuario autenticado.
    /// </summary>
    [HttpGet("mis/no-leidas/cantidad")]
    public async Task<ActionResult<NotificacionesNoLeidasDto>> CountUnreadMine(CancellationToken cancellationToken)
    {
        return Ok(await _notificaciones.CountUnreadMineAsync(GetActor(), cancellationToken));
    }

    /// <summary>
    /// Lista las notificaciones archivadas del usuario autenticado.
    /// </summary>
    [HttpGet("mis/archivadas")]
    public async Task<ActionResult<IReadOnlyCollection<NotificacionListItemDto>>> ListArchivedMine(
        [FromQuery] bool? leida,
        [FromQuery] TipoNotificacion? tipo,
        [FromQuery] DateOnly? fechaDesde,
        [FromQuery] DateOnly? fechaHasta,
        [FromQuery] string? entidadRelacionada,
        [FromQuery] int? entidadRelacionadaId,
        CancellationToken cancellationToken)
    {
        var filter = new NotificacionFilter(leida, tipo, fechaDesde, fechaHasta, entidadRelacionada, entidadRelacionadaId);
        return Ok(await _notificaciones.ListArchivedMineAsync(filter, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Obtiene una notificacion propia por identificador.
    /// </summary>
    [HttpGet("mis/{id:int}")]
    public async Task<ActionResult<NotificacionDetailsDto>> GetMineById(int id, CancellationToken cancellationToken)
    {
        return Ok(await _notificaciones.GetMineByIdAsync(id, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Marca una notificacion propia como leida.
    /// </summary>
    [HttpPost("mis/{id:int}/leer")]
    public async Task<IActionResult> MarkAsRead(int id, CancellationToken cancellationToken)
    {
        await _notificaciones.MarkAsReadAsync(id, GetActor(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Marca todas las notificaciones propias como leidas.
    /// </summary>
    [HttpPost("mis/leer-todas")]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken)
    {
        await _notificaciones.MarkAllAsReadAsync(GetActor(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Archiva una notificacion propia.
    /// </summary>
    [HttpPost("mis/{id:int}/archivar")]
    public async Task<IActionResult> Archive(int id, CancellationToken cancellationToken)
    {
        await _notificaciones.ArchiveAsync(id, GetActor(), cancellationToken);
        return NoContent();
    }

    private NotificacionActor GetActor()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userId, out var id))
        {
            throw new UnauthorizedAccessException("Usuario autenticado invalido.");
        }

        return new NotificacionActor(id);
    }
}
