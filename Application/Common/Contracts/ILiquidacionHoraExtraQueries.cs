using Application.LiquidacionesHorasExtras;
using Domain.Entities;

namespace Application.Common.Contracts;

public interface ILiquidacionHoraExtraQueries
{
    Task<LiquidacionHoraExtra?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<LiquidacionHoraExtra?> GetActiveBySolicitudHoraExtraAsync(int solicitudHoraExtraId, CancellationToken cancellationToken);
    Task<LiquidacionHoraExtraDetailsDto?> GetDetailsAsync(int id, CancellationToken cancellationToken);
    Task<List<SolicitudPendienteLiquidacionHoraExtraDto>> ListSolicitudesPendientesAsync(SolicitudPendienteLiquidacionHoraExtraFilter filter, CancellationToken cancellationToken);
    Task<List<LiquidacionHoraExtraListItemDto>> ListAsync(LiquidacionHoraExtraFilter filter, CancellationToken cancellationToken);
    Task<List<LiquidacionHoraExtraListItemDto>> ListMineAsync(int empleadoId, LiquidacionHoraExtraEmpleadoFilter filter, CancellationToken cancellationToken);
    Task<List<LiquidacionHoraExtraListItemDto>> ExportAsync(LiquidacionHoraExtraExportFilter filter, CancellationToken cancellationToken);
}
