using Application.Usuarios;

namespace Application.Sectores;

public sealed record CreateSectorRequest(string Nombre);

public sealed record UpdateSectorRequest(string Nombre);

public sealed record SetSectorActivoRequest(bool Activo);

public sealed record SectorDto(int Id, string Nombre, bool Activo);

public sealed record SectorDetailsDto(
    int Id,
    string Nombre,
    bool Activo,
    IReadOnlyCollection<UsuarioSimpleDto> Empleados,
    IReadOnlyCollection<UsuarioSimpleDto> Jefes);
