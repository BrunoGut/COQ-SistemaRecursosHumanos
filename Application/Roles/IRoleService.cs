namespace Application.Roles;

public interface IRoleService
{
    Task<IReadOnlyCollection<RoleDto>> ListAsync(CancellationToken cancellationToken);
    Task AssignRoleAsync(int usuarioId, int rolId, int? actorUserId, CancellationToken cancellationToken);
    Task RemoveRoleAsync(int usuarioId, int rolId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<RoleDto>> GetUserRolesAsync(int usuarioId, CancellationToken cancellationToken);
}
