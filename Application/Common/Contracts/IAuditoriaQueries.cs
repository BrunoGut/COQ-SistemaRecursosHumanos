using Application.Auditoria;

namespace Application.Common.Contracts;

public interface IAuditoriaQueries
{
    Task<List<AuditoriaListItemDto>> ListAsync(
        AuditoriaFilter filter,
        IReadOnlyCollection<string>? entidadesPermitidas,
        int registrosOmitidos,
        int maxRegistros,
        CancellationToken cancellationToken);

    Task<AuditoriaDetailsDto?> GetDetailsByIdAsync(
        int id,
        IReadOnlyCollection<string>? entidadesPermitidas,
        CancellationToken cancellationToken);

    Task<List<AuditoriaListItemDto>> ListByEntityAsync(
        string entidad,
        int entidadId,
        IReadOnlyCollection<string>? entidadesPermitidas,
        int registrosOmitidos,
        int maxRegistros,
        CancellationToken cancellationToken);

    Task<List<AuditoriaExportItemDto>> ExportAsync(
        AuditoriaFilter filter,
        IReadOnlyCollection<string>? entidadesPermitidas,
        int maxRegistros,
        CancellationToken cancellationToken);
}
