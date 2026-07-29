using Domain.Enums;

namespace Domain.Entities;

public class HistorialSolicitudUsoHorasCompensatorias
{
    public int Id { get; set; }
    public int SolicitudUsoHorasCompensatoriasId { get; set; }
    public EstadoSolicitudUsoHorasCompensatorias? EstadoAnterior { get; set; }
    public EstadoSolicitudUsoHorasCompensatorias EstadoNuevo { get; set; }
    public AccionHistorialSolicitudUsoHorasCompensatorias Accion { get; set; }
    public int RealizadoPorUsuarioId { get; set; }
    public DateTime FechaHora { get; set; }
    public string? Comentario { get; set; }

    public SolicitudUsoHorasCompensatorias? SolicitudUsoHorasCompensatorias { get; set; }
    public Usuario? RealizadoPorUsuario { get; set; }
}
