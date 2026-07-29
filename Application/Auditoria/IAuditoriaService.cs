namespace Application.Auditoria;

public interface IAuditoriaService
{
    Task RegistrarAsync(RegistrarAuditoriaRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<AuditoriaListItemDto>> ListForAdminAsync(AuditoriaFilter filter, AuditoriaActor actor, CancellationToken cancellationToken);
    Task<AuditoriaDetailsDto> GetByIdForAdminAsync(int id, AuditoriaActor actor, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<AuditoriaListItemDto>> ListByEntityForAdminAsync(string entidad, int entidadId, AuditoriaPagination pagination, AuditoriaActor actor, CancellationToken cancellationToken);
    Task<AuditoriaExportDto> ExportForAdminAsync(AuditoriaFilter filter, AuditoriaActor actor, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<AuditoriaListItemDto>> ListForRrhhAsync(AuditoriaFilter filter, AuditoriaActor actor, CancellationToken cancellationToken);
    Task<AuditoriaDetailsDto> GetByIdForRrhhAsync(int id, AuditoriaActor actor, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<AuditoriaListItemDto>> ListByEntityForRrhhAsync(string entidad, int entidadId, AuditoriaPagination pagination, AuditoriaActor actor, CancellationToken cancellationToken);
    Task<AuditoriaExportDto> ExportForRrhhAsync(AuditoriaFilter filter, AuditoriaActor actor, CancellationToken cancellationToken);
}
