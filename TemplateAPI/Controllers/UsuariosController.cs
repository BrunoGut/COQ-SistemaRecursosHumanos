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

    /// <summary>
    /// Crea un usuario.
    /// </summary>
    [Authorize(Roles = RoleNames.Administrador)]
    [HttpPost]
    public async Task<ActionResult<UsuarioDetailsDto>> Create(CreateUsuarioRequest request, CancellationToken cancellationToken)
    {
        var usuario = await _usuarios.CreateAsync(request, GetOptionalUserId(), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = usuario.Id }, usuario);
    }

    /// <summary>
    /// Lista usuarios con filtros opcionales.
    /// </summary>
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

    /// <summary>
    /// Obtiene un usuario por identificador.
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<UsuarioDetailsDto>> GetById(int id, CancellationToken cancellationToken)
    {
        return Ok(await _usuarios.GetByIdAsync(id, cancellationToken));
    }

    /// <summary>
    /// Actualiza los datos de un usuario.
    /// </summary>
    [Authorize(Roles = RoleNames.Administrador)]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<UsuarioDetailsDto>> Update(int id, UpdateUsuarioRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _usuarios.UpdateAsync(id, request, GetOptionalUserId(), cancellationToken));
    }

    /// <summary>
    /// Carga la imagen de perfil del usuario autenticado.
    /// </summary>
    [HttpPost("{id:int}/imagen-perfil")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(UsuarioImagenPerfilLimits.MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = UsuarioImagenPerfilLimits.MaxRequestBytes)]
    public async Task<ActionResult<UsuarioDetailsDto>> CargarImagenPerfil(
        int id,
        IFormFile? archivo,
        CancellationToken cancellationToken)
    {
        return Ok(await _usuarios.GuardarImagenPerfilAsync(id, GetUserId(), CreateImagenPerfilRequest(archivo), cancellationToken));
    }

    /// <summary>
    /// Actualiza la imagen de perfil del usuario autenticado.
    /// </summary>
    [HttpPut("{id:int}/imagen-perfil")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(UsuarioImagenPerfilLimits.MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = UsuarioImagenPerfilLimits.MaxRequestBytes)]
    public async Task<ActionResult<UsuarioDetailsDto>> ActualizarImagenPerfil(
        int id,
        IFormFile? archivo,
        CancellationToken cancellationToken)
    {
        return Ok(await _usuarios.GuardarImagenPerfilAsync(id, GetUserId(), CreateImagenPerfilRequest(archivo), cancellationToken));
    }

    /// <summary>
    /// Elimina la imagen de perfil del usuario autenticado.
    /// </summary>
    [HttpDelete("{id:int}/imagen-perfil")]
    public async Task<IActionResult> EliminarImagenPerfil(int id, CancellationToken cancellationToken)
    {
        await _usuarios.EliminarImagenPerfilAsync(id, GetUserId(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Activa o desactiva un usuario.
    /// </summary>
    [Authorize(Roles = RoleNames.Administrador)]
    [HttpPatch("{id:int}/estado")]
    public async Task<IActionResult> SetActivo(int id, SetUsuarioActivoRequest request, CancellationToken cancellationToken)
    {
        await _usuarios.SetActivoAsync(id, request.Activo, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Lista los jefes asociados a un usuario.
    /// </summary>
    [HttpGet("{id:int}/jefes")]
    public async Task<ActionResult<IReadOnlyCollection<UsuarioSimpleDto>>> GetJefes(int id, CancellationToken cancellationToken)
    {
        return Ok(await _usuarios.GetJefesAsync(id, cancellationToken));
    }

    /// <summary>
    /// Lista los empleados asociados a un usuario jefe.
    /// </summary>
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

    private int GetUserId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(userId, out var id) ? id : throw new UnauthorizedAccessException("Usuario autenticado invalido.");
    }

    private static GuardarUsuarioImagenPerfilRequest? CreateImagenPerfilRequest(IFormFile? archivo)
    {
        return archivo is null
            ? null
            : new GuardarUsuarioImagenPerfilRequest(archivo.ContentType, archivo.Length, archivo.OpenReadStream);
    }
}
