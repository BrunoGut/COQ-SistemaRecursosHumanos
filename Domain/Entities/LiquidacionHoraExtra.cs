using Domain.Enums;

namespace Domain.Entities;

public class LiquidacionHoraExtra
{
    public int Id { get; set; }
    public int SolicitudHoraExtraId { get; set; }
    public int EmpleadoId { get; set; }
    public string Periodo { get; set; } = string.Empty;
    public int CantidadMinutos { get; set; }
    public EstadoLiquidacionHoraExtra Estado { get; set; }
    public DateTime? FechaProcesamiento { get; set; }
    public int? ProcesadoPorUsuarioId { get; set; }
    public string? Observaciones { get; set; }
    public DateTime FechaCreacion { get; set; }
    public int CreadoPorUsuarioId { get; set; }
    public DateTime? FechaAnulacion { get; set; }
    public int? AnuladoPorUsuarioId { get; set; }
    public string? MotivoAnulacion { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public SolicitudHoraExtra? SolicitudHoraExtra { get; set; }
    public Usuario? Empleado { get; set; }
    public Usuario? ProcesadoPorUsuario { get; set; }
    public Usuario? CreadoPorUsuario { get; set; }
    public Usuario? AnuladoPorUsuario { get; set; }
}
