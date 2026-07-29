namespace Application.Auditoria;

public sealed record AuditoriaActor(
    int UsuarioId,
    bool EsAdministrador,
    bool EsRecursosHumanos);

public sealed record RegistrarAuditoriaRequest(
    int? UsuarioId,
    string Accion,
    string Entidad,
    int? EntidadId,
    string? DatosAnteriores,
    string? DatosNuevos,
    string? DireccionIp,
    string? UserAgent,
    string Resultado,
    string? DetalleError);

public sealed record AuditoriaFilter(
    int? UsuarioId,
    string? Accion,
    string? Entidad,
    int? EntidadId,
    DateTime? FechaDesdeUtc,
    DateTime? FechaHastaUtc,
    string? Resultado,
    string? DireccionIp,
    int? Limite,
    int? Pagina = null,
    int? TamanoPagina = null);

public sealed record AuditoriaPagination(
    int? Pagina,
    int? TamanoPagina,
    int? Limite = null);

public sealed record AuditoriaListItemDto(
    int Id,
    int? UsuarioId,
    string? UsuarioNombreUsuario,
    string Accion,
    string Entidad,
    int? EntidadId,
    DateTime FechaHoraUtc,
    string Resultado,
    string? DireccionIp);

public sealed record AuditoriaDetailsDto(
    int Id,
    int? UsuarioId,
    string? UsuarioNombreUsuario,
    string Accion,
    string Entidad,
    int? EntidadId,
    string? DatosAnteriores,
    string? DatosNuevos,
    DateTime FechaHoraUtc,
    string? DireccionIp,
    string? UserAgent,
    string Resultado,
    string? DetalleError);

public sealed record AuditoriaExportItemDto(
    int Id,
    int? UsuarioId,
    string? UsuarioNombreUsuario,
    string Accion,
    string Entidad,
    int? EntidadId,
    string? DatosAnteriores,
    string? DatosNuevos,
    DateTime FechaHoraUtc,
    string? DireccionIp,
    string? UserAgent,
    string Resultado,
    string? DetalleError);

public sealed record AuditoriaExportDto(
    string FileName,
    string ContentType,
    string Content);
