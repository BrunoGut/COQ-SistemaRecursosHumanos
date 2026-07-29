using Domain.Enums;

namespace Domain.Entities;

public class MovimientoBancoHoras
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public int? SolicitudHoraExtraId { get; set; }
    public int? SolicitudUsoHorasCompensatoriasId { get; set; }
    public TipoMovimientoBancoHoras TipoMovimiento { get; set; }
    public int CantidadMinutos { get; set; }
    public DateTime FechaMovimiento { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public string? Observaciones { get; set; }
    public int CreadoPorUsuarioId { get; set; }
    public DateTime FechaCreacion { get; set; }
    public bool Anulado { get; set; }
    public int? AnuladoPorUsuarioId { get; set; }
    public DateTime? FechaAnulacion { get; set; }
    public string? MotivoAnulacion { get; set; }
    public int? MovimientoRelacionadoId { get; set; }

    public Usuario? Empleado { get; set; }
    public SolicitudHoraExtra? SolicitudHoraExtra { get; set; }
    public SolicitudUsoHorasCompensatorias? SolicitudUsoHorasCompensatorias { get; set; }
    public Usuario? CreadoPorUsuario { get; set; }
    public Usuario? AnuladoPorUsuario { get; set; }
    public MovimientoBancoHoras? MovimientoRelacionado { get; set; }
    public ICollection<MovimientoBancoHoras> MovimientosRelacionados { get; set; } = new List<MovimientoBancoHoras>();
}
