namespace Application.Roles;

public sealed record CreateRoleRequest(string Nombre);

public sealed record UpdateRoleRequest(string Nombre);

public sealed record SetRoleActivoRequest(bool Activo);

public sealed record RoleDto(int Id, string Nombre, bool Activo);

public sealed record AssignRoleRequest(int RolId);
