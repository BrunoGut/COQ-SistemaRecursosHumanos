using Application.Common.Security;
using Application.Roles;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TemplateAPI.Controllers;

[ApiController]
[Authorize]
[Route("api/roles")]
public sealed class RolesController : ControllerBase
{
    private readonly IRoleService _roles;

    public RolesController(IRoleService roles)
    {
        _roles = roles;
    }

    /// <summary>
    /// Crea un rol.
    /// </summary>
    [Authorize(Roles = RoleNames.Administrador)]
    [HttpPost]
    public async Task<ActionResult<RoleDto>> Create(CreateRoleRequest request, CancellationToken cancellationToken)
    {
        var rol = await _roles.CreateAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, rol);
    }

    /// <summary>
    /// Lista los roles con filtro opcional por estado.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<RoleDto>>> List([FromQuery] bool? activo, CancellationToken cancellationToken)
    {
        return Ok(await _roles.ListAsync(activo, cancellationToken));
    }

    /// <summary>
    /// Actualiza el nombre de un rol.
    /// </summary>
    [Authorize(Roles = RoleNames.Administrador)]
    [HttpPatch("{id:int}")]
    public async Task<ActionResult<RoleDto>> Update(int id, UpdateRoleRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _roles.UpdateAsync(id, request, cancellationToken));
    }

    /// <summary>
    /// Activa o desactiva un rol.
    /// </summary>
    [Authorize(Roles = RoleNames.Administrador)]
    [HttpPost("{id:int}/estado")]
    public async Task<IActionResult> SetActivo(int id, SetRoleActivoRequest request, CancellationToken cancellationToken)
    {
        await _roles.SetActivoAsync(id, request.Activo, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Lista los roles asignados a un usuario.
    /// </summary>
    [HttpGet("usuarios/{usuarioId:int}")]
    public async Task<ActionResult<IReadOnlyCollection<RoleDto>>> GetUserRoles(int usuarioId, CancellationToken cancellationToken)
    {
        return Ok(await _roles.GetUserRolesAsync(usuarioId, cancellationToken));
    }

    /// <summary>
    /// Asigna un rol a un usuario.
    /// </summary>
    [Authorize(Roles = RoleNames.Administrador)]
    [HttpPost("usuarios/{usuarioId:int}")]
    public async Task<IActionResult> AssignRole(int usuarioId, AssignRoleRequest request, CancellationToken cancellationToken)
    {
        await _roles.AssignRoleAsync(usuarioId, request.RolId, null, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Quita un rol asignado a un usuario.
    /// </summary>
    [Authorize(Roles = RoleNames.Administrador)]
    [HttpDelete("usuarios/{usuarioId:int}/{rolId:int}")]
    public async Task<IActionResult> RemoveRole(int usuarioId, int rolId, CancellationToken cancellationToken)
    {
        await _roles.RemoveRoleAsync(usuarioId, rolId, cancellationToken);
        return NoContent();
    }
}
