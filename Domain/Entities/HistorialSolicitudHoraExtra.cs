using Domain.Enums;

namespace Domain.Entities;

public class HistorialSolicitudHoraExtra
{
    public int Id { get; set; }
    public int SolicitudHoraExtraId { get; set; }
    public EstadoSolicitudHoraExtra? EstadoAnterior { get; set; }
    public EstadoSolicitudHoraExtra EstadoNuevo { get; set; }
    public AccionHistorialSolicitudHoraExtra Accion { get; set; }
    public int RealizadoPorUsuarioId { get; set; }
    public DateTime FechaHora { get; set; }
    public string? Comentario { get; set; }

    public SolicitudHoraExtra? SolicitudHoraExtra { get; set; }
    public Usuario? RealizadoPorUsuario { get; set; }
}
