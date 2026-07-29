using System.Security.Claims;
using Application.Common.Security;
using Application.LiquidacionesHorasExtras;
using Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TemplateAPI.Controllers;

[ApiController]
[Authorize]
[Route("api/liquidaciones-horas-extras")]
public sealed class LiquidacionesHorasExtrasController : ControllerBase
{
    private readonly ILiquidacionHoraExtraService _liquidaciones;

    public LiquidacionesHorasExtrasController(ILiquidacionHoraExtraService liquidaciones)
    {
        _liquidaciones = liquidaciones;
    }

    /// <summary>
    /// Lista las liquidaciones de horas extras del usuario autenticado.
    /// </summary>
    [HttpGet("mis")]
    public async Task<ActionResult<IReadOnlyCollection<LiquidacionHoraExtraListItemDto>>> ListMine(
        [FromQuery] string? periodo,
        [FromQuery] EstadoLiquidacionHoraExtra? estado,
        CancellationToken cancellationToken)
    {
        var filter = new LiquidacionHoraExtraEmpleadoFilter(periodo, estado);
        return Ok(await _liquidaciones.ListMineAsync(filter, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Lista solicitudes de horas extras pendientes de liquidacion.
    /// </summary>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpGet("rrhh/solicitudes-pendientes")]
    public async Task<ActionResult<IReadOnlyCollection<SolicitudPendienteLiquidacionHoraExtraDto>>> ListSolicitudesPendientes(
        [FromQuery] int? empleadoId,
        [FromQuery] string? legajo,
        [FromQuery] int? sectorId,
        [FromQuery] string? periodo,
        [FromQuery] DateOnly? fechaCumplimientoDesde,
        [FromQuery] DateOnly? fechaCumplimientoHasta,
        [FromQuery] int? jefeResponsableId,
        CancellationToken cancellationToken)
    {
        var filter = new SolicitudPendienteLiquidacionHoraExtraFilter(empleadoId, legajo, sectorId, periodo, fechaCumplimientoDesde, fechaCumplimientoHasta, jefeResponsableId);
        return Ok(await _liquidaciones.ListSolicitudesPendientesAsync(filter, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Crea una liquidacion de horas extras.
    /// </summary>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpPost("rrhh")]
    public async Task<ActionResult<LiquidacionHoraExtraDetailsDto>> Create(CreateLiquidacionHoraExtraRequest request, CancellationToken cancellationToken)
    {
        var liquidacion = await _liquidaciones.CreateAsync(request, GetActor(), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = liquidacion.Id }, liquidacion);
    }

    /// <summary>
    /// Procesa una liquidacion de horas extras.
    /// </summary>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpPost("rrhh/{id:int}/procesar")]
    public async Task<ActionResult<LiquidacionHoraExtraDetailsDto>> Process(int id, ProcesarLiquidacionHoraExtraRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _liquidaciones.ProcessAsync(id, request, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Procesa un lote de liquidaciones de horas extras.
    /// </summary>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpPost("rrhh/procesar-lote")]
    public async Task<ActionResult<IReadOnlyCollection<LiquidacionHoraExtraDetailsDto>>> ProcessMany(ProcesarLiquidacionesHorasExtrasRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _liquidaciones.ProcessManyAsync(request, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Lista liquidaciones de horas extras para gestion de RRHH.
    /// </summary>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpGet("rrhh")]
    public async Task<ActionResult<IReadOnlyCollection<LiquidacionHoraExtraListItemDto>>> List(
        [FromQuery] int? empleadoId,
        [FromQuery] string? legajo,
        [FromQuery] int? sectorId,
        [FromQuery] string? periodo,
        [FromQuery] EstadoLiquidacionHoraExtra? estado,
        [FromQuery] DateOnly? fechaProcesamientoDesde,
        [FromQuery] DateOnly? fechaProcesamientoHasta,
        [FromQuery] int? procesadoPorUsuarioId,
        CancellationToken cancellationToken)
    {
        var filter = new LiquidacionHoraExtraFilter(empleadoId, legajo, sectorId, periodo, estado, fechaProcesamientoDesde, fechaProcesamientoHasta, procesadoPorUsuarioId);
        return Ok(await _liquidaciones.ListAsync(filter, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Exporta liquidaciones de horas extras por periodo.
    /// </summary>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpGet("rrhh/exportar")]
    public async Task<FileContentResult> Export(
        [FromQuery] string periodo,
        [FromQuery] EstadoLiquidacionHoraExtra? estado,
        CancellationToken cancellationToken)
    {
        var filter = new LiquidacionHoraExtraExportFilter(periodo, estado);
        var archivo = await _liquidaciones.ExportAsync(filter, GetActor(), cancellationToken);
        return File(archivo.Contenido, archivo.ContentType, archivo.NombreArchivo);
    }

    /// <summary>
    /// Obtiene una liquidacion de horas extras por identificador.
    /// </summary>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpGet("rrhh/{id:int}")]
    public async Task<ActionResult<LiquidacionHoraExtraDetailsDto>> GetById(int id, CancellationToken cancellationToken)
    {
        return Ok(await _liquidaciones.GetByIdAsync(id, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Anula una liquidacion de horas extras.
    /// </summary>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpPost("rrhh/{id:int}/anular")]
    public async Task<IActionResult> Anular(int id, AnularLiquidacionHoraExtraRequest request, CancellationToken cancellationToken)
    {
        await _liquidaciones.AnularAsync(id, request, GetActor(), cancellationToken);
        return NoContent();
    }

    private LiquidacionHoraExtraActor GetActor()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userId, out var id))
        {
            throw new UnauthorizedAccessException("Usuario autenticado invalido.");
        }

        return new LiquidacionHoraExtraActor(
            id,
            User.IsInRole(RoleNames.Administrador),
            User.IsInRole(RoleNames.Jefe),
            User.IsInRole(RoleNames.RecursosHumanos));
    }
}
