namespace Application.Usuarios;

public interface IUsuarioService
{
    Task<UsuarioDetailsDto> CreateAsync(CreateUsuarioRequest request, int? actorUserId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<UsuarioListItemDto>> ListAsync(UsuarioFilter filter, CancellationToken cancellationToken);
    Task<UsuarioDetailsDto> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<UsuarioDetailsDto> UpdateAsync(int id, UpdateUsuarioRequest request, int? actorUserId, CancellationToken cancellationToken);
    Task<UsuarioDetailsDto> GuardarImagenPerfilAsync(int id, int actorUserId, GuardarUsuarioImagenPerfilRequest? request, CancellationToken cancellationToken);
    Task EliminarImagenPerfilAsync(int id, int actorUserId, CancellationToken cancellationToken);
    Task SetActivoAsync(int id, bool activo, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<UsuarioSimpleDto>> GetJefesAsync(int empleadoId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<UsuarioSimpleDto>> GetEmpleadosAsync(int jefeId, CancellationToken cancellationToken);
}
