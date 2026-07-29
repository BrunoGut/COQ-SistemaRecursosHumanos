namespace Domain.Entities;

public class Auditoria
{
    public int Id { get; set; }
    public int? UsuarioId { get; set; }
    public string Accion { get; set; } = string.Empty;
    public string Entidad { get; set; } = string.Empty;
    public int? EntidadId { get; set; }
    public string? DatosAnteriores { get; set; }
    public string? DatosNuevos { get; set; }
    public DateTime FechaHoraUtc { get; set; }
    public string? DireccionIp { get; set; }
    public string? UserAgent { get; set; }
    public string Resultado { get; set; } = string.Empty;
    public string? DetalleError { get; set; }

    public Usuario? Usuario { get; set; }
}
