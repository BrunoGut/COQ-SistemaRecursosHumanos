using Application.Common.Security;
using Application.Sectores;
using Application.Usuarios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TemplateAPI.Controllers;

[ApiController]
[Authorize]
[Route("api/sectores")]
public sealed class SectoresController : ControllerBase
{
    private readonly ISectorService _sectores;

    public SectoresController(ISectorService sectores)
    {
        _sectores = sectores;
    }

    /// <summary>
    /// Crea un sector.
    /// </summary>
    [Authorize(Roles = RoleNames.Administrador)]
    [HttpPost]
    public async Task<ActionResult<SectorDto>> Create(CreateSectorRequest request, CancellationToken cancellationToken)
    {
        var sector = await _sectores.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = sector.Id }, sector);
    }

    /// <summary>
    /// Lista sectores con filtro opcional por estado.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<SectorDto>>> List([FromQuery] bool? activo, CancellationToken cancellationToken)
    {
        return Ok(await _sectores.ListAsync(activo, cancellationToken));
    }

    /// <summary>
    /// Obtiene un sector por identificador.
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<SectorDetailsDto>> GetById(int id, CancellationToken cancellationToken)
    {
        return Ok(await _sectores.GetByIdAsync(id, cancellationToken));
    }

    /// <summary>
    /// Actualiza los datos de un sector.
    /// </summary>
    [Authorize(Roles = RoleNames.Administrador)]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<SectorDto>> Update(int id, UpdateSectorRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _sectores.UpdateAsync(id, request, cancellationToken));
    }

    /// <summary>
    /// Activa o desactiva un sector.
    /// </summary>
    [Authorize(Roles = RoleNames.Administrador)]
    [HttpPatch("{id:int}/estado")]
    public async Task<IActionResult> SetActivo(int id, SetSectorActivoRequest request, CancellationToken cancellationToken)
    {
        await _sectores.SetActivoAsync(id, request.Activo, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Lista los empleados de un sector.
    /// </summary>
    [HttpGet("{id:int}/empleados")]
    public async Task<ActionResult<IReadOnlyCollection<UsuarioSimpleDto>>> GetEmpleados(int id, CancellationToken cancellationToken)
    {
        return Ok(await _sectores.GetEmpleadosAsync(id, cancellationToken));
    }

    /// <summary>
    /// Lista los jefes de un sector.
    /// </summary>
    [HttpGet("{id:int}/jefes")]
    public async Task<ActionResult<IReadOnlyCollection<UsuarioSimpleDto>>> GetJefes(int id, CancellationToken cancellationToken)
    {
        return Ok(await _sectores.GetJefesAsync(id, cancellationToken));
    }
}
