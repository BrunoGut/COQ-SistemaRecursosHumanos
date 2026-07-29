namespace Application.Auth;

public sealed record LoginRequest(string NombreUsuario, string Password);

public sealed record ChangeOwnPasswordRequest(string PasswordActual, string PasswordNueva);

public sealed record ResetPasswordRequest(string PasswordNueva);

public sealed record LoginResponse(
    int UsuarioId,
    string NombreUsuario,
    string Nombre,
    string Apellido,
    string? ImagenPerfilUrl,
    string Token,
    DateTime ExpiraUtc,
    IReadOnlyCollection<string> Roles,
    SectorBriefDto? Sector);

public sealed record AuthenticatedUserDto(
    int UsuarioId,
    string NombreUsuario,
    string Nombre,
    string Apellido,
    string? ImagenPerfilUrl,
    bool Activo,
    IReadOnlyCollection<string> Roles,
    SectorBriefDto? Sector);

public sealed record SectorBriefDto(int Id, string Nombre);
