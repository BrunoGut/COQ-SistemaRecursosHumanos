namespace Domain.Entities;

public class UsuarioRol
{
    public int UsuarioId { get; set; }
    public int RolId { get; set; }
    public DateTime FechaAsignacion { get; set; }
    public int? AsignadoPorUsuarioId { get; set; }
    public bool Activo { get; set; }

    public Usuario? Usuario { get; set; }
    public Rol? Rol { get; set; }
    public Usuario? AsignadoPorUsuario { get; set; }
}
