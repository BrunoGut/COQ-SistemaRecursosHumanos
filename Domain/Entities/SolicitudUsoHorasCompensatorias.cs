using Domain.Enums;

namespace Domain.Entities;

public class SolicitudUsoHorasCompensatorias
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public int SectorId { get; set; }
    public int? JefeResponsableId { get; set; }
    public DateOnly Fecha { get; set; }
    public TimeOnly HoraDesde { get; set; }
    public TimeOnly HoraHasta { get; set; }
    public int CantidadMinutos { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public string? ObservacionesEmpleado { get; set; }
    public EstadoSolicitudUsoHorasCompensatorias Estado { get; set; }
    public DateTime FechaSolicitud { get; set; }
    public DateTime? FechaResolucion { get; set; }
    public int? ResueltoPorUsuarioId { get; set; }
    public string? MotivoRechazo { get; set; }
    public DateTime? FechaCancelacion { get; set; }
    public int? CanceladoPorUsuarioId { get; set; }
    public string? MotivoCancelacion { get; set; }
    public int? MovimientoBancoHorasId { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public Usuario? Empleado { get; set; }
    public Sector? Sector { get; set; }
    public Usuario? JefeResponsable { get; set; }
    public Usuario? ResueltoPorUsuario { get; set; }
    public Usuario? CanceladoPorUsuario { get; set; }
    public MovimientoBancoHoras? MovimientoBancoHoras { get; set; }

    public ICollection<HistorialSolicitudUsoHorasCompensatorias> Historial { get; set; } = new List<HistorialSolicitudUsoHorasCompensatorias>();
}
