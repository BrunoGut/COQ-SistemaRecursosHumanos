namespace Domain.Entities;

public class Sector
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime FechaModificacion { get; set; }
    public bool EliminadoLogicamente { get; set; }

    public ICollection<Usuario> Usuarios { get; set; } = new List<Usuario>();
}
