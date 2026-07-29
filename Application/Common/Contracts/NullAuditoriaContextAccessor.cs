namespace Application.Common.Contracts;

internal sealed class NullAuditoriaContextAccessor : IAuditoriaContextAccessor
{
    public int? UsuarioId => null;
    public string? DireccionIp => null;
    public string? UserAgent => null;
}
