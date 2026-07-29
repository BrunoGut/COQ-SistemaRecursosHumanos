using System.Globalization;
using System.Text;
using Application.Common.Contracts;
using Application.Common.Exceptions;
using Domain.Entities;

namespace Application.Auditoria;

internal sealed class AuditoriaService : IAuditoriaService
{
    private const int DefaultListLimit = 500;
    private const int MaxListLimit = 1000;
    private const int DefaultExportLimit = 5000;
    private const int MaxExportLimit = 10000;
    private static readonly string[] RrhhEntidadesPermitidas =
    [
        "LiquidacionHoraExtra",
        "MovimientoBancoHoras",
        "SolicitudUsoHorasCompensatorias",
        "SolicitudHoraExtra"
    ];

    private static readonly string[] SensitiveMarkers =
    [
        "password",
        "passwordhash",
        "contrasena",
        "contraseña",
        "token",
        "credential",
        "credencial",
        "secret",
        "hash"
    ];

    private readonly IAuditoriaCommands _commands;
    private readonly IAuditoriaQueries _queries;

    public AuditoriaService(IAuditoriaQueries queries, IAuditoriaCommands commands)
    {
        _queries = queries;
        _commands = commands;
    }

    public async Task RegistrarAsync(RegistrarAuditoriaRequest request, CancellationToken cancellationToken)
    {
        ValidateRequired(request.Accion, "La accion es obligatoria.");
        ValidateRequired(request.Entidad, "La entidad es obligatoria.");
        ValidateRequired(request.Resultado, "El resultado es obligatorio.");
        ValidateNoSensitiveData(request.DatosAnteriores, nameof(request.DatosAnteriores));
        ValidateNoSensitiveData(request.DatosNuevos, nameof(request.DatosNuevos));
        ValidateNoSensitiveData(request.DetalleError, nameof(request.DetalleError));

        var auditoria = new Domain.Entities.Auditoria
        {
            UsuarioId = request.UsuarioId,
            Accion = request.Accion.Trim(),
            Entidad = request.Entidad.Trim(),
            EntidadId = request.EntidadId,
            DatosAnteriores = NormalizeOptional(request.DatosAnteriores),
            DatosNuevos = NormalizeOptional(request.DatosNuevos),
            FechaHoraUtc = DateTime.UtcNow,
            DireccionIp = NormalizeOptional(request.DireccionIp, 45),
            UserAgent = NormalizeOptional(request.UserAgent, 512),
            Resultado = request.Resultado.Trim(),
            DetalleError = NormalizeOptional(request.DetalleError, 2000)
        };

        await _commands.AddAsync(auditoria, cancellationToken);
    }

    public async Task<IReadOnlyCollection<AuditoriaListItemDto>> ListForAdminAsync(AuditoriaFilter filter, AuditoriaActor actor, CancellationToken cancellationToken)
    {
        EnsureAdmin(actor);
        ValidateFilter(filter);
        var pagination = NormalizePagination(new AuditoriaPagination(filter.Pagina, filter.TamanoPagina, filter.Limite));
        return await _queries.ListAsync(filter, null, pagination.RegistrosOmitidos, pagination.MaxRegistros, cancellationToken);
    }

    public async Task<AuditoriaDetailsDto> GetByIdForAdminAsync(int id, AuditoriaActor actor, CancellationToken cancellationToken)
    {
        EnsureAdmin(actor);
        return await _queries.GetDetailsByIdAsync(id, null, cancellationToken)
            ?? throw new NotFoundException("Registro de auditoria no encontrado.");
    }

    public async Task<IReadOnlyCollection<AuditoriaListItemDto>> ListByEntityForAdminAsync(string entidad, int entidadId, AuditoriaPagination pagination, AuditoriaActor actor, CancellationToken cancellationToken)
    {
        EnsureAdmin(actor);
        var normalizedEntity = NormalizeRequired(entidad, "La entidad es obligatoria.");
        var normalizedPagination = NormalizePagination(pagination);
        return await _queries.ListByEntityAsync(normalizedEntity, entidadId, null, normalizedPagination.RegistrosOmitidos, normalizedPagination.MaxRegistros, cancellationToken);
    }

    public async Task<AuditoriaExportDto> ExportForAdminAsync(AuditoriaFilter filter, AuditoriaActor actor, CancellationToken cancellationToken)
    {
        EnsureAdmin(actor);
        ValidateFilter(filter);
        var rows = await _queries.ExportAsync(filter, null, NormalizeLimit(filter.Limite, DefaultExportLimit, MaxExportLimit), cancellationToken);
        return CreateExport(rows);
    }

    public async Task<IReadOnlyCollection<AuditoriaListItemDto>> ListForRrhhAsync(AuditoriaFilter filter, AuditoriaActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        ValidateFilter(filter);
        EnsureRrhhEntityFilterAllowed(filter.Entidad);
        var pagination = NormalizePagination(new AuditoriaPagination(filter.Pagina, filter.TamanoPagina, filter.Limite));
        return await _queries.ListAsync(filter, RrhhEntidadesPermitidas, pagination.RegistrosOmitidos, pagination.MaxRegistros, cancellationToken);
    }

    public async Task<AuditoriaDetailsDto> GetByIdForRrhhAsync(int id, AuditoriaActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        return await _queries.GetDetailsByIdAsync(id, RrhhEntidadesPermitidas, cancellationToken)
            ?? throw new NotFoundException("Registro de auditoria no encontrado.");
    }

    public async Task<IReadOnlyCollection<AuditoriaListItemDto>> ListByEntityForRrhhAsync(string entidad, int entidadId, AuditoriaPagination pagination, AuditoriaActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        var normalizedEntity = NormalizeRequired(entidad, "La entidad es obligatoria.");
        EnsureRrhhEntityAllowed(normalizedEntity);
        var normalizedPagination = NormalizePagination(pagination);
        return await _queries.ListByEntityAsync(normalizedEntity, entidadId, RrhhEntidadesPermitidas, normalizedPagination.RegistrosOmitidos, normalizedPagination.MaxRegistros, cancellationToken);
    }

    public async Task<AuditoriaExportDto> ExportForRrhhAsync(AuditoriaFilter filter, AuditoriaActor actor, CancellationToken cancellationToken)
    {
        EnsureRrhhOrAdmin(actor);
        ValidateFilter(filter);
        EnsureRrhhEntityFilterAllowed(filter.Entidad);
        var rows = await _queries.ExportAsync(filter, RrhhEntidadesPermitidas, NormalizeLimit(filter.Limite, DefaultExportLimit, MaxExportLimit), cancellationToken);
        return CreateExport(rows);
    }

    private static AuditoriaExportDto CreateExport(IReadOnlyCollection<AuditoriaExportItemDto> rows)
    {
        var builder = new StringBuilder();
        AppendCsvLine(
            builder,
            "Id",
            "UsuarioId",
            "UsuarioNombreUsuario",
            "Accion",
            "Entidad",
            "EntidadId",
            "DatosAnteriores",
            "DatosNuevos",
            "FechaHoraUtc",
            "DireccionIp",
            "UserAgent",
            "Resultado",
            "DetalleError");

        foreach (var row in rows)
        {
            AppendCsvLine(
                builder,
                row.Id.ToString(CultureInfo.InvariantCulture),
                row.UsuarioId?.ToString(CultureInfo.InvariantCulture),
                row.UsuarioNombreUsuario,
                row.Accion,
                row.Entidad,
                row.EntidadId?.ToString(CultureInfo.InvariantCulture),
                row.DatosAnteriores,
                row.DatosNuevos,
                row.FechaHoraUtc.ToString("O", CultureInfo.InvariantCulture),
                row.DireccionIp,
                row.UserAgent,
                row.Resultado,
                row.DetalleError);
        }

        return new AuditoriaExportDto(
            $"auditoria-{DateTime.UtcNow:yyyyMMddHHmmss}.csv",
            "text/csv; charset=utf-8",
            builder.ToString());
    }

    private static void AppendCsvLine(StringBuilder builder, params string?[] values)
    {
        for (var index = 0; index < values.Length; index++)
        {
            if (index > 0)
            {
                builder.Append(',');
            }

            AppendCsvValue(builder, values[index]);
        }

        builder.AppendLine();
    }

    private static void AppendCsvValue(StringBuilder builder, string? value)
    {
        if (value is null)
        {
            return;
        }

        builder.Append('"');
        builder.Append(value.Replace("\"", "\"\"", StringComparison.Ordinal));
        builder.Append('"');
    }

    private static void ValidateFilter(AuditoriaFilter filter)
    {
        if (filter.FechaDesdeUtc.HasValue &&
            filter.FechaHastaUtc.HasValue &&
            filter.FechaDesdeUtc.Value > filter.FechaHastaUtc.Value)
        {
            throw new ApplicationValidationException("La fecha desde no puede ser mayor a la fecha hasta.");
        }
    }

    private static int NormalizeLimit(int? requestedLimit, int defaultLimit, int maxLimit)
    {
        if (!requestedLimit.HasValue)
        {
            return defaultLimit;
        }

        if (requestedLimit.Value <= 0)
        {
            throw new ApplicationValidationException("El limite debe ser mayor a cero.");
        }

        return Math.Min(requestedLimit.Value, maxLimit);
    }

    private static NormalizedPagination NormalizePagination(AuditoriaPagination pagination)
    {
        var page = NormalizePage(pagination.Pagina);
        var pageSize = NormalizeLimit(pagination.TamanoPagina ?? pagination.Limite, DefaultListLimit, MaxListLimit);
        var skippedRows = ((long)page - 1) * pageSize;

        if (skippedRows > int.MaxValue)
        {
            throw new ApplicationValidationException("La pagina solicitada excede el maximo permitido.");
        }

        return new NormalizedPagination((int)skippedRows, pageSize);
    }

    private static int NormalizePage(int? requestedPage)
    {
        if (!requestedPage.HasValue)
        {
            return 1;
        }

        if (requestedPage.Value <= 0)
        {
            throw new ApplicationValidationException("La pagina debe ser mayor a cero.");
        }

        return requestedPage.Value;
    }

    private static void EnsureRrhhEntityFilterAllowed(string? entidad)
    {
        if (string.IsNullOrWhiteSpace(entidad))
        {
            return;
        }

        EnsureRrhhEntityAllowed(entidad.Trim());
    }

    private static void EnsureRrhhEntityAllowed(string entidad)
    {
        if (!RrhhEntidadesPermitidas.Contains(entidad, StringComparer.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Recursos Humanos no puede consultar auditoria de esa entidad.");
        }
    }

    private static void EnsureAdmin(AuditoriaActor actor)
    {
        if (!actor.EsAdministrador)
        {
            throw new UnauthorizedAccessException("Se requiere rol Administrador.");
        }
    }

    private static void EnsureRrhhOrAdmin(AuditoriaActor actor)
    {
        if (!actor.EsRecursosHumanos && !actor.EsAdministrador)
        {
            throw new UnauthorizedAccessException("Se requiere rol RecursosHumanos o Administrador.");
        }
    }

    private static string NormalizeRequired(string value, string message)
    {
        ValidateRequired(value, message);
        return value.Trim();
    }

    private static void ValidateRequired(string? value, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ApplicationValidationException(message);
        }
    }

    private static void ValidateNoSensitiveData(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        if (SensitiveMarkers.Any(marker => value.Contains(marker, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ApplicationValidationException($"{fieldName} no debe contener contrasenas, hashes, tokens ni credenciales.");
        }
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static string? NormalizeOptional(string? value, int maxLength)
    {
        var normalized = NormalizeOptional(value);
        if (normalized is null || normalized.Length <= maxLength)
        {
            return normalized;
        }

        return normalized[..maxLength];
    }

    private sealed record NormalizedPagination(int RegistrosOmitidos, int MaxRegistros);
}
