using System.Globalization;
using Application.Common.Contracts;

namespace Infrastructure.Storage;

internal sealed class FileSystemUsuarioImagenPerfilStorage : IUsuarioImagenPerfilStorage
{
    private const string PublicPrefix = "/profile-images/usuarios/";
    private readonly string _webRootPath;

    public FileSystemUsuarioImagenPerfilStorage(string webRootPath)
    {
        _webRootPath = Path.GetFullPath(webRootPath);
    }

    public async Task<UsuarioImagenPerfilGuardada> SaveAsync(
        int usuarioId,
        Stream content,
        string extension,
        CancellationToken cancellationToken)
    {
        var usuarioIdText = usuarioId.ToString(CultureInfo.InvariantCulture);
        var directory = Path.Combine(_webRootPath, "profile-images", "usuarios", usuarioIdText);
        Directory.CreateDirectory(directory);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(directory, fileName);

        await using var output = File.Create(fullPath);
        await content.CopyToAsync(output, cancellationToken);

        return new UsuarioImagenPerfilGuardada($"{PublicPrefix}{usuarioIdText}/{fileName}");
    }

    public Task DeleteIfExistsAsync(string? imagenPerfilUrl, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var fullPath = ResolveLocalPath(imagenPerfilUrl);
        if (fullPath is not null)
        {
            TryDeleteFile(fullPath);
        }

        return Task.CompletedTask;
    }

    private string? ResolveLocalPath(string? imagenPerfilUrl)
    {
        if (string.IsNullOrWhiteSpace(imagenPerfilUrl) ||
            !imagenPerfilUrl.StartsWith(PublicPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var relativePath = imagenPerfilUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(_webRootPath, relativePath));
        var allowedRoot = Path.GetFullPath(Path.Combine(_webRootPath, "profile-images", "usuarios"));

        return fullPath.StartsWith(allowedRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            ? fullPath
            : null;
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
