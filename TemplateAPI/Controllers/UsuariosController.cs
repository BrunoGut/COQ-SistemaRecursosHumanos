using System.Security.Claims;
using Application.Common.Security;
using Application.Usuarios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TemplateAPI.Controllers;

[ApiController]
[Authorize]
[Route("api/usuarios")]
public sealed class UsuariosController : ControllerBase
{
    private readonly IUsuarioService _usuarios;

    public UsuariosController(IUsuarioService usuarios)
    {
        _usuarios = usuarios;
    }

    [Authorize(Roles = RoleNames.Administrador)]
    [HttpPost]
    public async Task<ActionResult<UsuarioDetailsDto>> Create(CreateUsuarioRequest request, CancellationToken cancellationToken)
    {
        var usuario = await _usuarios.CreateAsync(request, GetOptionalUserId(), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = usuario.Id }, usuario);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<UsuarioListItemDto>>> List(
        [FromQuery] string? nombre,
        [FromQuery] string? apellido,
        [FromQuery] string? legajo,
        [FromQuery] string? nombreUsuario,
        [FromQuery] int? sectorId,
        [FromQuery] int? rolId,
        [FromQuery] bool? activo,
        CancellationToken cancellationToken)
    {
        var filter = new UsuarioFilter(nombre, apellido, legajo, nombreUsuario, sectorId, rolId, activo);
        return Ok(await _usuarios.ListAsync(filter, cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<UsuarioDetailsDto>> GetById(int id, CancellationToken cancellationToken)
    {
        return Ok(await _usuarios.GetByIdAsync(id, cancellationToken));
    }

    [Authorize(Roles = RoleNames.Administrador)]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<UsuarioDetailsDto>> Update(int id, UpdateUsuarioRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _usuarios.UpdateAsync(id, request, GetOptionalUserId(), cancellationToken));
    }

    [Authorize(Roles = RoleNames.Administrador)]
    [HttpPatch("{id:int}/estado")]
    public async Task<IActionResult> SetActivo(int id, SetUsuarioActivoRequest request, CancellationToken cancellationToken)
    {
        await _usuarios.SetActivoAsync(id, request.Activo, cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:int}/jefes")]
    public async Task<ActionResult<IReadOnlyCollection<UsuarioSimpleDto>>> GetJefes(int id, CancellationToken cancellationToken)
    {
        return Ok(await _usuarios.GetJefesAsync(id, cancellationToken));
    }

    [HttpGet("{id:int}/empleados")]
    public async Task<ActionResult<IReadOnlyCollection<UsuarioSimpleDto>>> GetEmpleados(int id, CancellationToken cancellationToken)
    {
        return Ok(await _usuarios.GetEmpleadosAsync(id, cancellationToken));
    }

    private int? GetOptionalUserId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(userId, out var id) ? id : null;
    }
}
