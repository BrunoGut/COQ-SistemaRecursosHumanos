using System.Security.Claims;
using System.Text;
using Application.Auditoria;
using Application.Common.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TemplateAPI.Controllers;

[ApiController]
[Authorize]
[Route("api/auditoria")]
public sealed class AuditoriaController : ControllerBase
{
    private readonly IAuditoriaService _auditoria;

    public AuditoriaController(IAuditoriaService auditoria)
    {
        _auditoria = auditoria;
    }

    /// <summary>
    /// Lista registros de auditoria para administradores.
    /// </summary>
    [Authorize(Roles = RoleNames.Administrador)]
    [HttpGet("admin")]
    public async Task<ActionResult<IReadOnlyCollection<AuditoriaListItemDto>>> ListForAdmin(
        [FromQuery] int? usuarioId,
        [FromQuery] string? accion,
        [FromQuery] string? entidad,
        [FromQuery] int? entidadId,
        [FromQuery] DateTime? fechaDesdeUtc,
        [FromQuery] DateTime? fechaHastaUtc,
        [FromQuery] string? resultado,
        [FromQuery] string? direccionIp,
        [FromQuery] int? limite,
        [FromQuery] int? pagina,
        [FromQuery] int? tamanoPagina,
        CancellationToken cancellationToken)
    {
        var filter = new AuditoriaFilter(usuarioId, accion, entidad, entidadId, fechaDesdeUtc, fechaHastaUtc, resultado, direccionIp, limite, pagina, tamanoPagina);
        return Ok(await _auditoria.ListForAdminAsync(filter, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Obtiene un registro de auditoria por identificador para administradores.
    /// </summary>
    [Authorize(Roles = RoleNames.Administrador)]
    [HttpGet("admin/{id:int}")]
    public async Task<ActionResult<AuditoriaDetailsDto>> GetByIdForAdmin(int id, CancellationToken cancellationToken)
    {
        return Ok(await _auditoria.GetByIdForAdminAsync(id, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Lista registros de auditoria de una entidad para administradores.
    /// </summary>
    [Authorize(Roles = RoleNames.Administrador)]
    [HttpGet("admin/entidades/{entidad}/{entidadId:int}")]
    public async Task<ActionResult<IReadOnlyCollection<AuditoriaListItemDto>>> ListEntityForAdmin(
        string entidad,
        int entidadId,
        [FromQuery] int? limite,
        [FromQuery] int? pagina,
        [FromQuery] int? tamanoPagina,
        CancellationToken cancellationToken)
    {
        return Ok(await _auditoria.ListByEntityForAdminAsync(entidad, entidadId, new AuditoriaPagination(pagina, tamanoPagina, limite), GetActor(), cancellationToken));
    }

    /// <summary>
    /// Exporta registros de auditoria para administradores.
    /// </summary>
    [Authorize(Roles = RoleNames.Administrador)]
    [HttpGet("admin/exportar")]
    public async Task<IActionResult> ExportForAdmin(
        [FromQuery] int? usuarioId,
        [FromQuery] string? accion,
        [FromQuery] string? entidad,
        [FromQuery] int? entidadId,
        [FromQuery] DateTime? fechaDesdeUtc,
        [FromQuery] DateTime? fechaHastaUtc,
        [FromQuery] string? resultado,
        [FromQuery] string? direccionIp,
        [FromQuery] int? limite,
        CancellationToken cancellationToken)
    {
        var filter = new AuditoriaFilter(usuarioId, accion, entidad, entidadId, fechaDesdeUtc, fechaHastaUtc, resultado, direccionIp, limite);
        var export = await _auditoria.ExportForAdminAsync(filter, GetActor(), cancellationToken);
        return File(Encoding.UTF8.GetBytes(export.Content), export.ContentType, export.FileName);
    }

    /// <summary>
    /// Lista registros de auditoria para Recursos Humanos.
    /// </summary>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpGet("rrhh")]
    public async Task<ActionResult<IReadOnlyCollection<AuditoriaListItemDto>>> ListForRrhh(
        [FromQuery] int? usuarioId,
        [FromQuery] string? accion,
        [FromQuery] string? entidad,
        [FromQuery] int? entidadId,
        [FromQuery] DateTime? fechaDesdeUtc,
        [FromQuery] DateTime? fechaHastaUtc,
        [FromQuery] string? resultado,
        [FromQuery] string? direccionIp,
        [FromQuery] int? limite,
        [FromQuery] int? pagina,
        [FromQuery] int? tamanoPagina,
        CancellationToken cancellationToken)
    {
        var filter = new AuditoriaFilter(usuarioId, accion, entidad, entidadId, fechaDesdeUtc, fechaHastaUtc, resultado, direccionIp, limite, pagina, tamanoPagina);
        return Ok(await _auditoria.ListForRrhhAsync(filter, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Obtiene un registro de auditoria por identificador para Recursos Humanos.
    /// </summary>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpGet("rrhh/{id:int}")]
    public async Task<ActionResult<AuditoriaDetailsDto>> GetByIdForRrhh(int id, CancellationToken cancellationToken)
    {
        return Ok(await _auditoria.GetByIdForRrhhAsync(id, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Lista registros de auditoria de una entidad para Recursos Humanos.
    /// </summary>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpGet("rrhh/entidades/{entidad}/{entidadId:int}")]
    public async Task<ActionResult<IReadOnlyCollection<AuditoriaListItemDto>>> ListEntityForRrhh(
        string entidad,
        int entidadId,
        [FromQuery] int? limite,
        [FromQuery] int? pagina,
        [FromQuery] int? tamanoPagina,
        CancellationToken cancellationToken)
    {
        return Ok(await _auditoria.ListByEntityForRrhhAsync(entidad, entidadId, new AuditoriaPagination(pagina, tamanoPagina, limite), GetActor(), cancellationToken));
    }

    /// <summary>
    /// Exporta registros de auditoria para Recursos Humanos.
    /// </summary>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpGet("rrhh/exportar")]
    public async Task<IActionResult> ExportForRrhh(
        [FromQuery] int? usuarioId,
        [FromQuery] string? accion,
        [FromQuery] string? entidad,
        [FromQuery] int? entidadId,
        [FromQuery] DateTime? fechaDesdeUtc,
        [FromQuery] DateTime? fechaHastaUtc,
        [FromQuery] string? resultado,
        [FromQuery] string? direccionIp,
        [FromQuery] int? limite,
        CancellationToken cancellationToken)
    {
        var filter = new AuditoriaFilter(usuarioId, accion, entidad, entidadId, fechaDesdeUtc, fechaHastaUtc, resultado, direccionIp, limite);
        var export = await _auditoria.ExportForRrhhAsync(filter, GetActor(), cancellationToken);
        return File(Encoding.UTF8.GetBytes(export.Content), export.ContentType, export.FileName);
    }

    private AuditoriaActor GetActor()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userId, out var id))
        {
            throw new UnauthorizedAccessException("Usuario autenticado invalido.");
        }

        return new AuditoriaActor(
            id,
            User.IsInRole(RoleNames.Administrador),
            User.IsInRole(RoleNames.RecursosHumanos));
    }
}
