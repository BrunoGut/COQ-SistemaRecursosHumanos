namespace Application.Usuarios;

public static class UsuarioImagenPerfilLimits
{
    public const long MaxBytes = 2 * 1024 * 1024;
    public const long MaxRequestBytes = MaxBytes + 16 * 1024;
}
