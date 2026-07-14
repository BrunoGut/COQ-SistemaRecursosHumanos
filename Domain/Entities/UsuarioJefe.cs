namespace Domain.Entities;

public class UsuarioJefe
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public int JefeId { get; set; }
    public DateTime FechaDesde { get; set; }
    public DateTime? FechaHasta { get; set; }
    public bool Activo { get; set; }

    public Usuario? Empleado { get; set; }
    public Usuario? Jefe { get; set; }
}
