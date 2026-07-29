namespace Application.SolicitudesHorasExtras;

public interface ISolicitudHoraExtraService
{
    Task<SolicitudHoraExtraDetailsDto> CreateOwnAsync(CreateSolicitudHoraExtraRequest request, SolicitudHoraExtraActor actor, CancellationToken cancellationToken);
    Task<SolicitudHoraExtraDetailsDto> CreateForEmployeeAsync(CreateSolicitudHoraExtraAdminRequest request, SolicitudHoraExtraActor actor, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<SolicitudHoraExtraListItemDto>> ListMineAsync(SolicitudHoraExtraEmpleadoFilter filter, SolicitudHoraExtraActor actor, CancellationToken cancellationToken);
    Task<SolicitudHoraExtraDetailsDto> GetMineByIdAsync(int id, SolicitudHoraExtraActor actor, CancellationToken cancellationToken);
    Task<SolicitudHoraExtraDetailsDto> UpdateMineAsync(int id, UpdateSolicitudHoraExtraRequest request, SolicitudHoraExtraActor actor, CancellationToken cancellationToken);
    Task CancelMineAsync(int id, CancelSolicitudHoraExtraRequest request, SolicitudHoraExtraActor actor, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<SolicitudHoraExtraListItemDto>> ListPendingForBossAsync(SolicitudHoraExtraJefeSectorFilter filter, SolicitudHoraExtraActor actor, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<SolicitudHoraExtraListItemDto>> ListApprovedForBossAsync(SolicitudHoraExtraJefeSectorFilter filter, SolicitudHoraExtraActor actor, CancellationToken cancellationToken);
    Task<SolicitudHoraExtraDetailsDto> GetForBossAsync(int id, SolicitudHoraExtraActor actor, CancellationToken cancellationToken);
    Task ApproveAsBossAsync(int id, SolicitudHoraExtraActor actor, CancellationToken cancellationToken);
    Task RejectAsBossAsync(int id, RechazarSolicitudHoraExtraRequest request, SolicitudHoraExtraActor actor, CancellationToken cancellationToken);
    Task MarkFulfilledAsBossAsync(int id, MarcarSolicitudHoraExtraCumplidaRequest request, SolicitudHoraExtraActor actor, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<SolicitudHoraExtraListItemDto>> ListPendingForRrhhAsync(SolicitudHoraExtraRrhhFilter filter, SolicitudHoraExtraActor actor, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<SolicitudHoraExtraListItemDto>> ListApprovedForRrhhAsync(SolicitudHoraExtraRrhhFilter filter, SolicitudHoraExtraActor actor, CancellationToken cancellationToken);
    Task<SolicitudHoraExtraDetailsDto> GetForRrhhAsync(int id, SolicitudHoraExtraActor actor, CancellationToken cancellationToken);
    Task ApproveAsRrhhAsync(int id, SolicitudHoraExtraActor actor, CancellationToken cancellationToken);
    Task RejectAsRrhhAsync(int id, RechazarSolicitudHoraExtraRequest request, SolicitudHoraExtraActor actor, CancellationToken cancellationToken);
    Task MarkFulfilledAsRrhhAsync(int id, MarcarSolicitudHoraExtraCumplidaRequest request, SolicitudHoraExtraActor actor, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<SolicitudHoraExtraListItemDto>> ListAllAsync(SolicitudHoraExtraAdminFilter filter, SolicitudHoraExtraActor actor, CancellationToken cancellationToken);
    Task<SolicitudHoraExtraDetailsDto> GetByIdForAdminAsync(int id, SolicitudHoraExtraActor actor, CancellationToken cancellationToken);
    Task ApproveAsAdminAsync(int id, SolicitudHoraExtraActor actor, CancellationToken cancellationToken);
    Task RejectAsAdminAsync(int id, RechazarSolicitudHoraExtraRequest request, SolicitudHoraExtraActor actor, CancellationToken cancellationToken);
    Task ResolveBossApprovalAsAdminAsync(int id, ResolverAprobacionSolicitudHoraExtraRequest request, SolicitudHoraExtraActor actor, CancellationToken cancellationToken);
    Task ResolveRrhhApprovalAsAdminAsync(int id, ResolverAprobacionSolicitudHoraExtraRequest request, SolicitudHoraExtraActor actor, CancellationToken cancellationToken);
    Task CancelAsManagementAsync(int id, CancelSolicitudHoraExtraRequest request, SolicitudHoraExtraActor actor, CancellationToken cancellationToken);
    Task MarkFulfilledAsAdminAsync(int id, MarcarSolicitudHoraExtraCumplidaRequest request, SolicitudHoraExtraActor actor, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<HistorialSolicitudHoraExtraDto>> GetHistorialAsync(int solicitudId, SolicitudHoraExtraActor actor, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<HistorialSolicitudHoraExtraDto>> SearchHistorialAsync(
        HistorialSolicitudHoraExtraFilter filter,
        HistorialSolicitudHoraExtraPagination pagination,
        SolicitudHoraExtraActor actor,
        CancellationToken cancellationToken);
}
