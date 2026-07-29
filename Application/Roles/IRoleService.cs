namespace Application.Roles;

public interface IRoleService
{
    Task<RoleDto> CreateAsync(CreateRoleRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<RoleDto>> ListAsync(bool? activo, CancellationToken cancellationToken);
    Task<RoleDto> UpdateAsync(int id, UpdateRoleRequest request, CancellationToken cancellationToken);
    Task SetActivoAsync(int id, bool activo, CancellationToken cancellationToken);
    Task AssignRoleAsync(int usuarioId, int rolId, int? actorUserId, CancellationToken cancellationToken);
    Task RemoveRoleAsync(int usuarioId, int rolId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<RoleDto>> GetUserRolesAsync(int usuarioId, CancellationToken cancellationToken);
}
