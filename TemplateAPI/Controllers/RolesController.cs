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

    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<RoleDto>>> List(CancellationToken cancellationToken)
    {
        return Ok(await _roles.ListAsync(cancellationToken));
    }

    [HttpGet("usuarios/{usuarioId:int}")]
    public async Task<ActionResult<IReadOnlyCollection<RoleDto>>> GetUserRoles(int usuarioId, CancellationToken cancellationToken)
    {
        return Ok(await _roles.GetUserRolesAsync(usuarioId, cancellationToken));
    }

    [Authorize(Roles = RoleNames.Administrador)]
    [HttpPost("usuarios/{usuarioId:int}")]
    public async Task<IActionResult> AssignRole(int usuarioId, AssignRoleRequest request, CancellationToken cancellationToken)
    {
        await _roles.AssignRoleAsync(usuarioId, request.RolId, null, cancellationToken);
        return NoContent();
    }

    [Authorize(Roles = RoleNames.Administrador)]
    [HttpDelete("usuarios/{usuarioId:int}/{rolId:int}")]
    public async Task<IActionResult> RemoveRole(int usuarioId, int rolId, CancellationToken cancellationToken)
    {
        await _roles.RemoveRoleAsync(usuarioId, rolId, cancellationToken);
        return NoContent();
    }
}
