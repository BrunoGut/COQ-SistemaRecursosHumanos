using Application.SolicitudesHorasExtras;
using Domain.Entities;

namespace Application.Common.Contracts;

public interface ISolicitudHoraExtraQueries
{
    Task<SolicitudHoraExtra?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<SolicitudHoraExtraDetailsDto?> GetDetailsAsync(int id, CancellationToken cancellationToken);
    Task<bool> ExistsOverlappingActiveAsync(int empleadoId, DateOnly fecha, TimeOnly horaEntrada, TimeOnly horaSalida, int? excludingId, CancellationToken cancellationToken);
    Task<bool> IsActiveBossOfEmployeeAsync(int jefeId, int empleadoId, CancellationToken cancellationToken);
    Task<List<SolicitudHoraExtraListItemDto>> ListMineAsync(int empleadoId, SolicitudHoraExtraEmpleadoFilter filter, CancellationToken cancellationToken);
    Task<List<SolicitudHoraExtraListItemDto>> ListPendingForBossAsync(int jefeId, SolicitudHoraExtraJefeSectorFilter filter, CancellationToken cancellationToken);
    Task<List<SolicitudHoraExtraListItemDto>> ListApprovedForBossAsync(int jefeId, SolicitudHoraExtraJefeSectorFilter filter, CancellationToken cancellationToken);
    Task<List<SolicitudHoraExtraListItemDto>> ListPendingForRrhhAsync(SolicitudHoraExtraRrhhFilter filter, CancellationToken cancellationToken);
    Task<List<SolicitudHoraExtraListItemDto>> ListApprovedForRrhhAsync(SolicitudHoraExtraRrhhFilter filter, CancellationToken cancellationToken);
    Task<List<SolicitudHoraExtraListItemDto>> ListAllAsync(SolicitudHoraExtraAdminFilter filter, CancellationToken cancellationToken);
    Task<List<HistorialSolicitudHoraExtraDto>> GetHistorialAsync(int solicitudId, CancellationToken cancellationToken);
    Task<List<HistorialSolicitudHoraExtraDto>> SearchHistorialAsync(
        HistorialSolicitudHoraExtraFilter filter,
        int? jefeId,
        int registrosOmitidos,
        int maxRegistros,
        CancellationToken cancellationToken);
}
