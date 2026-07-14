using Application.Common.Contracts;
using Application.Common.Exceptions;

namespace Application.Auth;

internal sealed class AuthService : IAuthService
{
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(12);
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly IUsuarioCommands _usuarioCommands;
    private readonly IUsuarioQueries _usuarioQueries;

    public AuthService(
        IUsuarioQueries usuarioQueries,
        IUsuarioCommands usuarioCommands,
        IPasswordHasher passwordHasher,
        ITokenService tokenService)
    {
        _usuarioQueries = usuarioQueries;
        _usuarioCommands = usuarioCommands;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        ValidarTexto(request.NombreUsuario, "El nombre de usuario es obligatorio.");
        ValidarTexto(request.Password, "La contraseña es obligatoria.");

        var usuario = await _usuarioQueries.GetByNombreUsuarioWithRolesAsync(request.NombreUsuario.Trim(), cancellationToken);
        if (usuario is null || usuario.EliminadoLogicamente || !usuario.Activo)
        {
            throw new UnauthorizedAccessException("Credenciales inválidas.");
        }

        if (!_passwordHasher.Verify(request.Password, usuario.PasswordHash))
        {
            throw new UnauthorizedAccessException("Credenciales inválidas.");
        }

        var roles = usuario.Roles
            .Where(usuarioRol => usuarioRol.Activo && usuarioRol.Rol is not null)
            .Select(usuarioRol => usuarioRol.Rol!.Nombre)
            .OrderBy(nombre => nombre)
            .ToList();

        return new LoginResponse(
            usuario.Id,
            usuario.NombreUsuario,
            usuario.Nombre,
            usuario.Apellido,
            _tokenService.CreateToken(usuario, roles),
            DateTime.UtcNow.Add(TokenLifetime),
            roles,
            usuario.Sector is null ? null : new SectorBriefDto(usuario.Sector.Id, usuario.Sector.Nombre));
    }

    public Task LogoutAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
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

        await _usuarioCommands.ChangePasswordAsync(userId, _passwordHasher.Hash(request.PasswordNueva), DateTime.UtcNow, cancellationToken);
    }

    public async Task ResetPasswordByAdminAsync(int userId, ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        ValidarTexto(request.PasswordNueva, "La nueva contraseña es obligatoria.");

        _ = await _usuarioQueries.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.");

        await _usuarioCommands.ChangePasswordAsync(userId, _passwordHasher.Hash(request.PasswordNueva), DateTime.UtcNow, cancellationToken);
    }

    private static void ValidarTexto(string value, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ApplicationValidationException(message);
        }
    }
}
