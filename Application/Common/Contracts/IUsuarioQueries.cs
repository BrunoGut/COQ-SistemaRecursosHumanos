using Application.Usuarios;
using Domain.Entities;

namespace Application.Common.Contracts;

public interface IUsuarioQueries
{
    Task<Usuario?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<Usuario?> GetByIdWithRolesAsync(int id, CancellationToken cancellationToken);
    Task<Usuario?> GetByNombreUsuarioWithRolesAsync(string nombreUsuario, CancellationToken cancellationToken);
    Task<bool> ExistsByNombreUsuarioAsync(string nombreUsuario, int? excludingId, CancellationToken cancellationToken);
    Task<bool> ExistsByLegajoAsync(string legajo, int? excludingId, CancellationToken cancellationToken);
    Task<List<UsuarioListItemDto>> ListAsync(UsuarioFilter filter, CancellationToken cancellationToken);
    Task<UsuarioDetailsDto?> GetDetailsAsync(int id, CancellationToken cancellationToken);
    Task<List<UsuarioSimpleDto>> GetActiveUsersByRoleNameAsync(string roleName, CancellationToken cancellationToken);
    Task<List<UsuarioSimpleDto>> GetActiveBossesByEmployeeAsync(int empleadoId, CancellationToken cancellationToken);
    Task<List<UsuarioSimpleDto>> GetActiveEmployeesByBossAsync(int jefeId, CancellationToken cancellationToken);
    Task<List<UsuarioSimpleDto>> GetActiveEmployeesBySectorAsync(int sectorId, CancellationToken cancellationToken);
    Task<List<UsuarioSimpleDto>> GetActiveBossesBySectorAsync(int sectorId, CancellationToken cancellationToken);
}
