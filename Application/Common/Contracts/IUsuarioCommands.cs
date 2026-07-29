using Domain.Entities;

namespace Application.Common.Contracts;

public interface IUsuarioCommands
{
    Task AddAsync(Usuario usuario, IReadOnlyCollection<UsuarioRol> roles, CancellationToken cancellationToken);
    Task UpdateAsync(Usuario usuario, IReadOnlyCollection<int> activeRoleIds, int? actorUserId, DateTime utcNow, CancellationToken cancellationToken);
    Task UpdateImagenPerfilUrlAsync(int usuarioId, string? imagenPerfilUrl, DateTime utcNow, CancellationToken cancellationToken);
    Task SetActivoAsync(int usuarioId, bool activo, DateTime utcNow, CancellationToken cancellationToken);
    Task ChangePasswordAsync(int usuarioId, string passwordHash, DateTime utcNow, CancellationToken cancellationToken);
    Task AssignRoleAsync(int usuarioId, int rolId, int? actorUserId, DateTime utcNow, CancellationToken cancellationToken);
    Task RemoveRoleAsync(int usuarioId, int rolId, DateTime utcNow, CancellationToken cancellationToken);
    Task FinishActiveBossAssignmentsForEmployeeAsync(int empleadoId, DateTime utcNow, CancellationToken cancellationToken);
    Task FinishActiveAssignmentsForBossAsync(int jefeId, DateTime utcNow, CancellationToken cancellationToken);
    Task AddBossAssignmentsForEmployeeAsync(int empleadoId, int sectorId, DateTime utcNow, CancellationToken cancellationToken);
    Task AddEmployeeAssignmentsForBossAsync(int jefeId, int sectorId, DateTime utcNow, CancellationToken cancellationToken);
}
