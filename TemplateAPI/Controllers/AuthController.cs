using System.Security.Claims;
using Application.Auth;
using Application.Common.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TemplateAPI.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>
    /// Autentica un usuario y devuelve el token de acceso.
    /// </summary>
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _authService.LoginAsync(request, cancellationToken));
    }

    /// <summary>
    /// Cierra la sesion del usuario autenticado.
    /// </summary>
    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await _authService.LogoutAsync(cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Obtiene los datos del usuario autenticado.
    /// </summary>
    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<AuthenticatedUserDto>> Me(CancellationToken cancellationToken)
    {
        return Ok(await _authService.GetAuthenticatedUserAsync(GetUserId(), cancellationToken));
    }

    /// <summary>
    /// Cambia la contrasena del usuario autenticado.
    /// </summary>
    [Authorize]
    [HttpPut("me/password")]
    public async Task<IActionResult> ChangeOwnPassword(ChangeOwnPasswordRequest request, CancellationToken cancellationToken)
    {
        await _authService.ChangeOwnPasswordAsync(GetUserId(), request, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Restablece la contrasena de un usuario como administrador.
    /// </summary>
    [Authorize(Roles = RoleNames.Administrador)]
    [HttpPut("users/{id:int}/password")]
    public async Task<IActionResult> ResetPassword(int id, ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await _authService.ResetPasswordByAdminAsync(id, request, cancellationToken);
        return NoContent();
    }

    private int GetUserId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(userId, out var id) ? id : throw new UnauthorizedAccessException("Usuario autenticado inválido.");
    }
}
