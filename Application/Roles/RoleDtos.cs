namespace Application.Roles;

public sealed record RoleDto(int Id, string Nombre);

public sealed record AssignRoleRequest(int RolId);
