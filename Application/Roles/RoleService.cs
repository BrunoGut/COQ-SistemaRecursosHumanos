using Application.Common.Contracts;
using Application.Common.Exceptions;
using Application.Common.Security;

namespace Application.Roles;

internal sealed class RoleService : IRoleService
{
    private readonly IRolQueries _rolQueries;
    private readonly IUsuarioCommands _usuarioCommands;
    private readonly IUsuarioQueries _usuarioQueries;

    public RoleService(IRolQueries rolQueries, IUsuarioQueries usuarioQueries, IUsuarioCommands usuarioCommands)
    {
        _rolQueries = rolQueries;
        _usuarioQueries = usuarioQueries;
        _usuarioCommands = usuarioCommands;
    }

    public async Task<IReadOnlyCollection<RoleDto>> ListAsync(CancellationToken cancellationToken)
    {
        var roles = await _rolQueries.ListAsync(cancellationToken);
        return roles.Select(rol => new RoleDto(rol.Id, rol.Nombre)).ToList();
    }

    public async Task AssignRoleAsync(int usuarioId, int rolId, int? actorUserId, CancellationToken cancellationToken)
    {
        var usuario = await _usuarioQueries.GetByIdWithRolesAsync(usuarioId, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.");

        var rol = await _rolQueries.GetByIdAsync(rolId, cancellationToken)
            ?? throw new NotFoundException("Rol no encontrado.");

        var utcNow = DateTime.UtcNow;
        var eraJefe = usuario.Roles.Any(usuarioRol => usuarioRol.Activo && usuarioRol.Rol?.Nombre == RoleNames.Jefe);

        await _usuarioCommands.AssignRoleAsync(usuarioId, rolId, actorUserId, utcNow, cancellationToken);

        if (!eraJefe && rol.Nombre == RoleNames.Jefe && usuario.Activo)
        {
            await _usuarioCommands.AddEmployeeAssignmentsForBossAsync(usuarioId, usuario.SectorId, utcNow, cancellationToken);
        }
    }

    public async Task RemoveRoleAsync(int usuarioId, int rolId, CancellationToken cancellationToken)
    {
        _ = await _usuarioQueries.GetByIdWithRolesAsync(usuarioId, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.");

        var rol = await _rolQueries.GetByIdAsync(rolId, cancellationToken)
            ?? throw new NotFoundException("Rol no encontrado.");

        var utcNow = DateTime.UtcNow;
        await _usuarioCommands.RemoveRoleAsync(usuarioId, rolId, utcNow, cancellationToken);

        if (rol.Nombre == RoleNames.Jefe)
        {
            await _usuarioCommands.FinishActiveAssignmentsForBossAsync(usuarioId, utcNow, cancellationToken);
        }
    }

    public async Task<IReadOnlyCollection<RoleDto>> GetUserRolesAsync(int usuarioId, CancellationToken cancellationToken)
    {
        var usuario = await _usuarioQueries.GetByIdWithRolesAsync(usuarioId, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.");

        return usuario.Roles
            .Where(usuarioRol => usuarioRol.Activo && usuarioRol.Rol is not null)
            .Select(usuarioRol => new RoleDto(usuarioRol.RolId, usuarioRol.Rol!.Nombre))
            .OrderBy(rol => rol.Nombre)
            .ToList();
    }
}
