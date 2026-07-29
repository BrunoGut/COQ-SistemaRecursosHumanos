namespace Application.Usuarios;

public sealed record CreateUsuarioRequest(
    string NombreUsuario,
    string Nombre,
    string Apellido,
    string Password,
    string Legajo,
    int? SectorId,
    IReadOnlyCollection<int> RolIds);

public sealed record UpdateUsuarioRequest(
    string NombreUsuario,
    string Nombre,
    string Apellido,
    string Legajo,
    int? SectorId,
    IReadOnlyCollection<int> RolIds,
    bool Activo);

public sealed record SetUsuarioActivoRequest(bool Activo);

public sealed record UsuarioFilter(
    string? Nombre,
    string? Apellido,
    string? Legajo,
    string? NombreUsuario,
    int? SectorId,
    int? RolId,
    bool? Activo);

public sealed record UsuarioListItemDto(
    int Id,
    string NombreUsuario,
    string Nombre,
    string Apellido,
    string? ImagenPerfilUrl,
    string Legajo,
    bool Activo,
    int? SectorId,
    string? Sector,
    IReadOnlyCollection<string> Roles);

public sealed record UsuarioDetailsDto(
    int Id,
    string NombreUsuario,
    string Nombre,
    string Apellido,
    string? ImagenPerfilUrl,
    string Legajo,
    bool Activo,
    int? SectorId,
    string? Sector,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<UsuarioSimpleDto> Jefes);

public sealed record UsuarioSimpleDto(int Id, string NombreUsuario, string Nombre, string Apellido, string? ImagenPerfilUrl, string Legajo);

public sealed record GuardarUsuarioImagenPerfilRequest(string ContentType, long LongitudBytes, Func<Stream> OpenReadStream);
