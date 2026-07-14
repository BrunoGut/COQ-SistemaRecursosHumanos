using Application.Common.Contracts;
using Application.Common.Exceptions;
using Application.Common.Security;
using Domain.Entities;

namespace Application.Usuarios;

internal sealed class UsuarioService : IUsuarioService
{
    private readonly IPasswordHasher _passwordHasher;
    private readonly IRolQueries _rolQueries;
    private readonly ISectorQueries _sectorQueries;
    private readonly IUsuarioCommands _usuarioCommands;
    private readonly IUsuarioQueries _usuarioQueries;

    public UsuarioService(
        IUsuarioQueries usuarioQueries,
        IUsuarioCommands usuarioCommands,
        ISectorQueries sectorQueries,
        IRolQueries rolQueries,
        IPasswordHasher passwordHasher)
    {
        _usuarioQueries = usuarioQueries;
        _usuarioCommands = usuarioCommands;
        _sectorQueries = sectorQueries;
        _rolQueries = rolQueries;
        _passwordHasher = passwordHasher;
    }

    public async Task<UsuarioDetailsDto> CreateAsync(CreateUsuarioRequest request, int? actorUserId, CancellationToken cancellationToken)
    {
        ValidarCreate(request);

        var sector = await _sectorQueries.GetByIdAsync(request.SectorId, cancellationToken)
            ?? throw new NotFoundException("Sector no encontrado.");

        if (!sector.Activo || sector.EliminadoLogicamente)
        {
            throw new BusinessRuleException("No se puede asignar un usuario a un sector inactivo.");
        }

        await ValidarUnicidadAsync(request.NombreUsuario, request.Legajo, null, cancellationToken);
        var roles = await ObtenerRolesValidosAsync(request.RolIds, cancellationToken);

        var utcNow = DateTime.UtcNow;
        var usuario = new Usuario
        {
            NombreUsuario = request.NombreUsuario.Trim(),
            Nombre = request.Nombre.Trim(),
            Apellido = request.Apellido.Trim(),
            PasswordHash = _passwordHasher.Hash(request.Password),
            Legajo = request.Legajo.Trim(),
            SectorId = request.SectorId,
            Activo = true,
            FechaCreacion = utcNow,
            FechaModificacion = utcNow,
            EliminadoLogicamente = false
        };

        var usuarioRoles = roles.Select(rol => new UsuarioRol
        {
            Usuario = usuario,
            RolId = rol.Id,
            FechaAsignacion = utcNow,
            AsignadoPorUsuarioId = actorUserId,
            Activo = true
        }).ToList();

        await _usuarioCommands.AddAsync(usuario, usuarioRoles, cancellationToken);
        await _usuarioCommands.AddBossAssignmentsForEmployeeAsync(usuario.Id, usuario.SectorId, utcNow, cancellationToken);

        if (roles.Any(rol => rol.Nombre == RoleNames.Jefe))
        {
            await _usuarioCommands.AddEmployeeAssignmentsForBossAsync(usuario.Id, usuario.SectorId, utcNow, cancellationToken);
        }

        return await GetByIdAsync(usuario.Id, cancellationToken);
    }

    public async Task<IReadOnlyCollection<UsuarioListItemDto>> ListAsync(UsuarioFilter filter, CancellationToken cancellationToken)
    {
        return await _usuarioQueries.ListAsync(filter, cancellationToken);
    }

    public async Task<UsuarioDetailsDto> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return await _usuarioQueries.GetDetailsAsync(id, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.");
    }

    public async Task<UsuarioDetailsDto> UpdateAsync(int id, UpdateUsuarioRequest request, int? actorUserId, CancellationToken cancellationToken)
    {
        ValidarUpdate(request);

        var usuarioActual = await _usuarioQueries.GetByIdWithRolesAsync(id, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.");

        var sector = await _sectorQueries.GetByIdAsync(request.SectorId, cancellationToken)
            ?? throw new NotFoundException("Sector no encontrado.");

        if (!sector.Activo || sector.EliminadoLogicamente)
        {
            throw new BusinessRuleException("No se puede asignar un usuario a un sector inactivo.");
        }

        await ValidarUnicidadAsync(request.NombreUsuario, request.Legajo, id, cancellationToken);
        var roles = await ObtenerRolesValidosAsync(request.RolIds, cancellationToken);

        var utcNow = DateTime.UtcNow;
        var eraJefe = usuarioActual.Roles.Any(usuarioRol => usuarioRol.Activo && usuarioRol.Rol?.Nombre == RoleNames.Jefe);
        var esJefe = roles.Any(rol => rol.Nombre == RoleNames.Jefe);
        var cambioSector = usuarioActual.SectorId != request.SectorId;

        var usuario = new Usuario
        {
            Id = id,
            NombreUsuario = request.NombreUsuario.Trim(),
            Nombre = request.Nombre.Trim(),
            Apellido = request.Apellido.Trim(),
            Legajo = request.Legajo.Trim(),
            SectorId = request.SectorId,
            Activo = request.Activo,
            FechaModificacion = utcNow
        };

        await _usuarioCommands.UpdateAsync(usuario, roles.Select(rol => rol.Id).ToList(), actorUserId, utcNow, cancellationToken);

        if (cambioSector || !request.Activo)
        {
            await _usuarioCommands.FinishActiveBossAssignmentsForEmployeeAsync(id, utcNow, cancellationToken);
        }

        if (request.Activo && cambioSector)
        {
            await _usuarioCommands.AddBossAssignmentsForEmployeeAsync(id, request.SectorId, utcNow, cancellationToken);
        }

        if (eraJefe && (!esJefe || cambioSector || !request.Activo))
        {
            await _usuarioCommands.FinishActiveAssignmentsForBossAsync(id, utcNow, cancellationToken);
        }

        if (request.Activo && esJefe && (!eraJefe || cambioSector))
        {
            await _usuarioCommands.AddEmployeeAssignmentsForBossAsync(id, request.SectorId, utcNow, cancellationToken);
        }

        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task SetActivoAsync(int id, bool activo, CancellationToken cancellationToken)
    {
        var usuario = await _usuarioQueries.GetByIdWithRolesAsync(id, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.");

        var utcNow = DateTime.UtcNow;
        await _usuarioCommands.SetActivoAsync(id, activo, utcNow, cancellationToken);

        if (activo)
        {
            await _usuarioCommands.AddBossAssignmentsForEmployeeAsync(id, usuario.SectorId, utcNow, cancellationToken);

            if (usuario.Roles.Any(usuarioRol => usuarioRol.Activo && usuarioRol.Rol?.Nombre == RoleNames.Jefe))
            {
                await _usuarioCommands.AddEmployeeAssignmentsForBossAsync(id, usuario.SectorId, utcNow, cancellationToken);
            }
        }
        else
        {
            await _usuarioCommands.FinishActiveBossAssignmentsForEmployeeAsync(id, utcNow, cancellationToken);
            await _usuarioCommands.FinishActiveAssignmentsForBossAsync(id, utcNow, cancellationToken);
        }
    }

    public async Task<IReadOnlyCollection<UsuarioSimpleDto>> GetJefesAsync(int empleadoId, CancellationToken cancellationToken)
    {
        return await _usuarioQueries.GetActiveBossesByEmployeeAsync(empleadoId, cancellationToken);
    }

    public async Task<IReadOnlyCollection<UsuarioSimpleDto>> GetEmpleadosAsync(int jefeId, CancellationToken cancellationToken)
    {
        return await _usuarioQueries.GetActiveEmployeesByBossAsync(jefeId, cancellationToken);
    }

    private async Task ValidarUnicidadAsync(string nombreUsuario, string legajo, int? excludingId, CancellationToken cancellationToken)
    {
        if (await _usuarioQueries.ExistsByNombreUsuarioAsync(nombreUsuario.Trim(), excludingId, cancellationToken))
        {
            throw new ConflictException("El nombre de usuario ya existe.");
        }

        if (await _usuarioQueries.ExistsByLegajoAsync(legajo.Trim(), excludingId, cancellationToken))
        {
            throw new ConflictException("El legajo ya existe.");
        }
    }

    private async Task<List<Rol>> ObtenerRolesValidosAsync(IReadOnlyCollection<int> roleIds, CancellationToken cancellationToken)
    {
        if (roleIds.Count == 0)
        {
            throw new ApplicationValidationException("Debe asignarse al menos un rol.");
        }

        var roleIdsUnicos = roleIds.Distinct().ToList();
        var roles = await _rolQueries.GetByIdsAsync(roleIdsUnicos, cancellationToken);
        if (roles.Count != roleIdsUnicos.Count)
        {
            throw new ApplicationValidationException("Uno o más roles no existen.");
        }

        return roles;
    }

    private static void ValidarCreate(CreateUsuarioRequest request)
    {
        ValidarTexto(request.NombreUsuario, "El nombre de usuario es obligatorio.");
        ValidarTexto(request.Nombre, "El nombre es obligatorio.");
        ValidarTexto(request.Apellido, "El apellido es obligatorio.");
        ValidarTexto(request.Password, "La contraseña es obligatoria.");
        ValidarTexto(request.Legajo, "El legajo es obligatorio.");
    }

    private static void ValidarUpdate(UpdateUsuarioRequest request)
    {
        ValidarTexto(request.NombreUsuario, "El nombre de usuario es obligatorio.");
        ValidarTexto(request.Nombre, "El nombre es obligatorio.");
        ValidarTexto(request.Apellido, "El apellido es obligatorio.");
        ValidarTexto(request.Legajo, "El legajo es obligatorio.");
    }

    private static void ValidarTexto(string value, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ApplicationValidationException(message);
        }
    }
}
