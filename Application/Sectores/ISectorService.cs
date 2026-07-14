using Application.Usuarios;

namespace Application.Sectores;

public interface ISectorService
{
    Task<SectorDto> CreateAsync(CreateSectorRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<SectorDto>> ListAsync(bool? activo, CancellationToken cancellationToken);
    Task<SectorDetailsDto> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<SectorDto> UpdateAsync(int id, UpdateSectorRequest request, CancellationToken cancellationToken);
    Task SetActivoAsync(int id, bool activo, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<UsuarioSimpleDto>> GetEmpleadosAsync(int sectorId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<UsuarioSimpleDto>> GetJefesAsync(int sectorId, CancellationToken cancellationToken);
}
