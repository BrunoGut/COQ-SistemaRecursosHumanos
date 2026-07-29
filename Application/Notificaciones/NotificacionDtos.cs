using Domain.Enums;

namespace Application.Notificaciones;

public sealed record NotificacionActor(int UsuarioId);

public sealed record NotificacionFilter(
    bool? Leida,
    TipoNotificacion? Tipo,
    DateOnly? FechaDesde,
    DateOnly? FechaHasta,
    string? EntidadRelacionada,
    int? EntidadRelacionadaId);

public sealed record NotificacionListItemDto(
    int Id,
    TipoNotificacion Tipo,
    string Titulo,
    string Mensaje,
    string? EntidadRelacionada,
    int? EntidadRelacionadaId,
    DateTime FechaCreacion,
    DateTime? FechaLectura,
    bool Leida);

public sealed record NotificacionDetailsDto(
    int Id,
    int UsuarioDestinatarioId,
    TipoNotificacion Tipo,
    string Titulo,
    string Mensaje,
    string? EntidadRelacionada,
    int? EntidadRelacionadaId,
    DateTime FechaCreacion,
    DateTime? FechaLectura,
    DateTime? FechaArchivado,
    bool Leida,
    bool Archivada);

public sealed record NotificacionesNoLeidasDto(int Total);
