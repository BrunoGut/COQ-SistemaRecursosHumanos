using Application.Reportes;

namespace Application.LiquidacionesHorasExtras;

public interface ILiquidacionHoraExtraService
{
    Task<IReadOnlyCollection<SolicitudPendienteLiquidacionHoraExtraDto>> ListSolicitudesPendientesAsync(SolicitudPendienteLiquidacionHoraExtraFilter filter, LiquidacionHoraExtraActor actor, CancellationToken cancellationToken);
    Task<LiquidacionHoraExtraDetailsDto> CreateAsync(CreateLiquidacionHoraExtraRequest request, LiquidacionHoraExtraActor actor, CancellationToken cancellationToken);
    Task<LiquidacionHoraExtraDetailsDto> ProcessAsync(int id, ProcesarLiquidacionHoraExtraRequest request, LiquidacionHoraExtraActor actor, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<LiquidacionHoraExtraDetailsDto>> ProcessManyAsync(ProcesarLiquidacionesHorasExtrasRequest request, LiquidacionHoraExtraActor actor, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<LiquidacionHoraExtraListItemDto>> ListAsync(LiquidacionHoraExtraFilter filter, LiquidacionHoraExtraActor actor, CancellationToken cancellationToken);
    Task<LiquidacionHoraExtraDetailsDto> GetByIdAsync(int id, LiquidacionHoraExtraActor actor, CancellationToken cancellationToken);
    Task AnularAsync(int id, AnularLiquidacionHoraExtraRequest request, LiquidacionHoraExtraActor actor, CancellationToken cancellationToken);
    Task<ReporteArchivoDto> ExportAsync(LiquidacionHoraExtraExportFilter filter, LiquidacionHoraExtraActor actor, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<LiquidacionHoraExtraListItemDto>> ListMineAsync(LiquidacionHoraExtraEmpleadoFilter filter, LiquidacionHoraExtraActor actor, CancellationToken cancellationToken);
}
