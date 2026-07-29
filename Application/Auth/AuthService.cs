using Application.Auditoria;
using Application.Common.Contracts;
using Application.Common.Exceptions;
using Application.Notificaciones;
using Domain.Entities;
using Domain.Enums;

namespace Application.Auth;

internal sealed class AuthService : IAuthService
{
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(12);
    private readonly IAuditoriaContextAccessor _auditoriaContext;
    private readonly IAuditoriaService _auditoriaService;
    private readonly IPasswordHasher _passwordHasher;
    private readonly INotificacionCommands _notificacionCommands;
    private readonly ITokenService _tokenService;
    private readonly IUsuarioCommands _usuarioCommands;
    private readonly IUsuarioQueries _usuarioQueries;

    public AuthService(
        IUsuarioQueries usuarioQueries,
        IUsuarioCommands usuarioCommands,
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        INotificacionCommands notificacionCommands,
        IAuditoriaService auditoriaService,
        IAuditoriaContextAccessor auditoriaContext)
    {
        _usuarioQueries = usuarioQueries;
        _usuarioCommands = usuarioCommands;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _notificacionCommands = notificacionCommands;
        _auditoriaService = auditoriaService;
        _auditoriaContext = auditoriaContext;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        ValidarTexto(request.NombreUsuario, "El nombre de usuario es obligatorio.");
        ValidarTexto(request.Password, "La contraseña es obligatoria.");

        var usuario = await _usuarioQueries.GetByNombreUsuarioWithRolesAsync(request.NombreUsuario.Trim(), cancellationToken);
        if (usuario is null || usuario.EliminadoLogicamente || !usuario.Activo)
        {
            await RegisterAccessAuditAsync(
                usuario?.Id,
                "Inicio de sesion",
                "Fallido",
                "La autenticacion fue rechazada.",
                cancellationToken);
            throw CreateAuditedUnauthorizedException("Credenciales inválidas.");
        }

        if (!_passwordHasher.Verify(request.Password, usuario.PasswordHash))
        {
            await RegisterAccessAuditAsync(
                usuario.Id,
                "Inicio de sesion",
                "Fallido",
                "La autenticacion fue rechazada.",
                cancellationToken);
            throw CreateAuditedUnauthorizedException("Credenciales inválidas.");
        }

        var roles = usuario.Roles
            .Where(usuarioRol => usuarioRol.Activo && usuarioRol.Rol is not null)
            .Select(usuarioRol => usuarioRol.Rol!.Nombre)
            .OrderBy(nombre => nombre)
            .ToList();

        var response = new LoginResponse(
            usuario.Id,
            usuario.NombreUsuario,
            usuario.Nombre,
            usuario.Apellido,
            usuario.ImagenPerfilUrl,
            _tokenService.CreateToken(usuario, roles),
            DateTime.UtcNow.Add(TokenLifetime),
            roles,
            usuario.Sector is null ? null : new SectorBriefDto(usuario.Sector.Id, usuario.Sector.Nombre));

        await RegisterAccessAuditAsync(
            usuario.Id,
            "Inicio de sesion",
            "Exitoso",
            null,
            cancellationToken);

        return response;
    }

    public async Task LogoutAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await RegisterAccessAuditAsync(
            _auditoriaContext.UsuarioId,
            "Cierre de sesion",
            "Exitoso",
            null,
            cancellationToken);
    }

    public async Task<AuthenticatedUserDto> GetAuthenticatedUserAsync(int userId, CancellationToken cancellationToken)
    {
        var usuario = await _usuarioQueries.GetByIdWithRolesAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.");

        var roles = usuario.Roles
            .Where(usuarioRol => usuarioRol.Activo && usuarioRol.Rol is not null)
            .Select(usuarioRol => usuarioRol.Rol!.Nombre)
            .OrderBy(nombre => nombre)
            .ToList();

        return new AuthenticatedUserDto(
            usuario.Id,
            usuario.NombreUsuario,
            usuario.Nombre,
            usuario.Apellido,
            usuario.ImagenPerfilUrl,
            usuario.Activo,
            roles,
            usuario.Sector is null ? null : new SectorBriefDto(usuario.Sector.Id, usuario.Sector.Nombre));
    }

    public async Task ChangeOwnPasswordAsync(int userId, ChangeOwnPasswordRequest request, CancellationToken cancellationToken)
    {
        ValidarTexto(request.PasswordActual, "La contraseña actual es obligatoria.");
        ValidarTexto(request.PasswordNueva, "La nueva contraseña es obligatoria.");

        var usuario = await _usuarioQueries.GetByIdWithRolesAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.");

        if (!_passwordHasher.Verify(request.PasswordActual, usuario.PasswordHash))
        {
            throw new UnauthorizedAccessException("La contraseña actual no es válida.");
        }

        var utcNow = DateTime.UtcNow;
        await _usuarioCommands.ChangePasswordAsync(userId, _passwordHasher.Hash(request.PasswordNueva), utcNow, cancellationToken);
        await NotifyUsuarioModificadoAsync(userId, "Se modifico la contrasena de tu usuario.", utcNow, cancellationToken);
    }

    public async Task ResetPasswordByAdminAsync(int userId, ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        ValidarTexto(request.PasswordNueva, "La nueva contraseña es obligatoria.");

        _ = await _usuarioQueries.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.");

        var utcNow = DateTime.UtcNow;
        await _usuarioCommands.ChangePasswordAsync(userId, _passwordHasher.Hash(request.PasswordNueva), utcNow, cancellationToken);
        await NotifyUsuarioModificadoAsync(userId, "Un administrador restablecio la contrasena de tu usuario.", utcNow, cancellationToken);
    }

    private Task NotifyUsuarioModificadoAsync(int usuarioId, string mensaje, DateTime utcNow, CancellationToken cancellationToken)
    {
        var notificaciones = NotificacionFactory.CreateMany(
            [usuarioId],
            TipoNotificacion.UsuarioModificado,
            "Usuario modificado",
            mensaje,
            nameof(Usuario),
            usuarioId,
            utcNow);

        return _notificacionCommands.AddRangeAsync(notificaciones, cancellationToken);
    }

    private Task RegisterAccessAuditAsync(
        int? usuarioId,
        string action,
        string result,
        string? errorDetail,
        CancellationToken cancellationToken)
    {
        return _auditoriaService.RegistrarAsync(
            new RegistrarAuditoriaRequest(
                usuarioId,
                action,
                nameof(Usuario),
                usuarioId,
                null,
                null,
                _auditoriaContext.DireccionIp,
                _auditoriaContext.UserAgent,
                result,
                errorDetail),
            cancellationToken);
    }

    private static UnauthorizedAccessException CreateAuditedUnauthorizedException(string message)
    {
        var exception = new UnauthorizedAccessException(message);
        exception.Data["AuditoriaRegistrada"] = true;
        return exception;
    }

    private static void ValidarTexto(string value, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ApplicationValidationException(message);
        }
    }
}
