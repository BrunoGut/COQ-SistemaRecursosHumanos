using Domain.Enums;

namespace Domain.Entities;

public class Notificacion
{
    public int Id { get; set; }
    public int UsuarioDestinatarioId { get; set; }
    public TipoNotificacion Tipo { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Mensaje { get; set; } = string.Empty;
    public string? EntidadRelacionada { get; set; }
    public int? EntidadRelacionadaId { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaLectura { get; set; }
    public DateTime? FechaArchivado { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public Usuario? UsuarioDestinatario { get; set; }
}
