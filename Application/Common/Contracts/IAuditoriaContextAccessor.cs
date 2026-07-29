namespace Application.Common.Contracts;

public interface IAuditoriaContextAccessor
{
    int? UsuarioId { get; }
    string? DireccionIp { get; }
    string? UserAgent { get; }
}
