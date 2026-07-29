using Application.SolicitudesUsoHorasCompensatorias;
using Domain.Entities;

namespace Application.Common.Contracts;

public interface ISolicitudUsoHorasCompensatoriasQueries
{
    Task<SolicitudUsoHorasCompensatorias?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<SolicitudUsoHorasCompensatoriasDetailsDto?> GetDetailsAsync(int id, CancellationToken cancellationToken);
    Task<bool> IsActiveBossOfEmployeeAsync(int jefeId, int empleadoId, CancellationToken cancellationToken);
    Task<List<SolicitudUsoHorasCompensatoriasListItemDto>> ListMineAsync(int empleadoId, SolicitudUsoHorasCompensatoriasEmpleadoFilter filter, CancellationToken cancellationToken);
    Task<List<SolicitudUsoHorasCompensatoriasListItemDto>> ListPendingForBossAsync(int jefeId, SolicitudUsoHorasCompensatoriasJefeFilter filter, CancellationToken cancellationToken);
    Task<List<SolicitudUsoHorasCompensatoriasListItemDto>> ListAllAsync(SolicitudUsoHorasCompensatoriasAdminFilter filter, CancellationToken cancellationToken);
}
