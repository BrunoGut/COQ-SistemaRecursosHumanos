using Domain.Enums;

namespace Domain.Entities;

public class SolicitudHoraExtra
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public int SectorId { get; set; }
    public int? JefeSectorAprobadorId { get; set; }
    public EstadoAprobacionJefeSector EstadoAprobacionJefeSector { get; set; }
    public DateTime? FechaAprobacionJefeSector { get; set; }
    public string? MotivoRechazoJefeSector { get; set; }
    public int? UsuarioRrhhAprobadorId { get; set; }
    public EstadoAprobacionRrhh EstadoAprobacionRrhh { get; set; }
    public DateTime? FechaAprobacionRrhh { get; set; }
    public string? MotivoRechazoRrhh { get; set; }
    public DateOnly Fecha { get; set; }
    public TimeOnly HoraEntrada { get; set; }
    public TimeOnly HoraSalida { get; set; }
    public int CantidadMinutos { get; set; }
    public string DescripcionTareas { get; set; } = string.Empty;
    public TipoCompensacionHoraExtra TipoCompensacion { get; set; }
    public EstadoSolicitudHoraExtra Estado { get; set; }
    public string? ObservacionesEmpleado { get; set; }
    public DateTime FechaSolicitud { get; set; }
    public DateTime? FechaCancelacion { get; set; }
    public int? CanceladoPorUsuarioId { get; set; }
    public string? MotivoCancelacion { get; set; }
    public TimeOnly? HoraEntradaReal { get; set; }
    public TimeOnly? HoraSalidaReal { get; set; }
    public int? CantidadMinutosReal { get; set; }
    public DateTime? FechaCumplimiento { get; set; }
    public int? CumplimientoConfirmadoPorUsuarioId { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public Usuario? Empleado { get; set; }
    public Sector? Sector { get; set; }
    public Usuario? JefeSectorAprobador { get; set; }
    public Usuario? UsuarioRrhhAprobador { get; set; }
    public Usuario? CanceladoPorUsuario { get; set; }
    public Usuario? CumplimientoConfirmadoPorUsuario { get; set; }

    public ICollection<HistorialSolicitudHoraExtra> Historial { get; set; } = new List<HistorialSolicitudHoraExtra>();
    public ICollection<LiquidacionHoraExtra> LiquidacionesHorasExtras { get; set; } = new List<LiquidacionHoraExtra>();
}
