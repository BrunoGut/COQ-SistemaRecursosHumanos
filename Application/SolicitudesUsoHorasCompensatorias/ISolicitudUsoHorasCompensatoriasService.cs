namespace Application.SolicitudesUsoHorasCompensatorias;

public interface ISolicitudUsoHorasCompensatoriasService
{
    Task<SolicitudUsoHorasCompensatoriasDetailsDto> CreateOwnAsync(CreateSolicitudUsoHorasCompensatoriasRequest request, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken);
    Task<SolicitudUsoHorasCompensatoriasDetailsDto> CreateForEmployeeAsync(CreateSolicitudUsoHorasCompensatoriasAdminRequest request, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<SolicitudUsoHorasCompensatoriasListItemDto>> ListMineAsync(SolicitudUsoHorasCompensatoriasEmpleadoFilter filter, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken);
    Task<SolicitudUsoHorasCompensatoriasDetailsDto> GetMineByIdAsync(int id, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken);
    Task CancelMineAsync(int id, CancelSolicitudUsoHorasCompensatoriasRequest request, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<SolicitudUsoHorasCompensatoriasListItemDto>> ListPendingForBossAsync(SolicitudUsoHorasCompensatoriasJefeFilter filter, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken);
    Task ApproveAsBossAsync(int id, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken);
    Task RejectAsBossAsync(int id, RechazarSolicitudUsoHorasCompensatoriasRequest request, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken);
    Task MarkAsUsedAsync(int id, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<SolicitudUsoHorasCompensatoriasListItemDto>> ListAllAsync(SolicitudUsoHorasCompensatoriasAdminFilter filter, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken);
    Task<SolicitudUsoHorasCompensatoriasDetailsDto> GetByIdForManagementAsync(int id, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken);
    Task ApproveAsManagementAsync(int id, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken);
    Task RejectAsManagementAsync(int id, RechazarSolicitudUsoHorasCompensatoriasRequest request, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken);
    Task CancelAsManagementAsync(int id, CancelSolicitudUsoHorasCompensatoriasRequest request, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken);
    Task<BancoMovimientoUsoHorasCompensatoriasDto> GetMovimientoAsync(int id, SolicitudUsoHorasCompensatoriasActor actor, CancellationToken cancellationToken);
}
