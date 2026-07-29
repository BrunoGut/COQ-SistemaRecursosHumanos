namespace Domain.Entities;

public class Usuario
{
    public int Id { get; set; }
    public string NombreUsuario { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Apellido { get; set; } = string.Empty;
    public string? ImagenPerfilUrl { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public string Legajo { get; set; } = string.Empty;
    public int? SectorId { get; set; }
    public Sector? Sector { get; set; }
    public bool Activo { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime FechaModificacion { get; set; }
    public bool EliminadoLogicamente { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public ICollection<UsuarioRol> Roles { get; set; } = new List<UsuarioRol>();
    public ICollection<UsuarioJefe> JefesAsignados { get; set; } = new List<UsuarioJefe>();
    public ICollection<UsuarioJefe> EmpleadosAsignados { get; set; } = new List<UsuarioJefe>();
}
