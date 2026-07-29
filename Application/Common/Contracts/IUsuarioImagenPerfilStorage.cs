namespace Application.Common.Contracts;

public interface IUsuarioImagenPerfilStorage
{
    Task<UsuarioImagenPerfilGuardada> SaveAsync(int usuarioId, Stream content, string extension, CancellationToken cancellationToken);
    Task DeleteIfExistsAsync(string? imagenPerfilUrl, CancellationToken cancellationToken);
}

public sealed record UsuarioImagenPerfilGuardada(string Url);
