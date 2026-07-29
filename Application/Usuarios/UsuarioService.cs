using Application.Common.Contracts;
using Application.Common.Exceptions;
using Application.Common.Security;
using Application.Notificaciones;
using Domain.Entities;
using Domain.Enums;

namespace Application.Usuarios;

internal sealed class UsuarioService : IUsuarioService
{
    private const int ImagenPerfilSignatureBytes = 12;

    private static readonly IReadOnlyDictionary<string, string> ImagenPerfilExtensions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["image/jpeg"] = ".jpg",
        ["image/jpg"] = ".jpg",
        ["image/png"] = ".png",
        ["image/webp"] = ".webp"
    };

    private readonly IPasswordHasher _passwordHasher;
    private readonly IUsuarioImagenPerfilStorage _imagenPerfilStorage;
    private readonly INotificacionCommands _notificacionCommands;
    private readonly IRolQueries _rolQueries;
    private readonly ISectorQueries _sectorQueries;
    private readonly IUsuarioCommands _usuarioCommands;
    private readonly IUsuarioQueries _usuarioQueries;

    public UsuarioService(
        IUsuarioQueries usuarioQueries,
        IUsuarioCommands usuarioCommands,
        ISectorQueries sectorQueries,
        IRolQueries rolQueries,
        IPasswordHasher passwordHasher,
        IUsuarioImagenPerfilStorage imagenPerfilStorage,
        INotificacionCommands notificacionCommands)
    {
        _usuarioQueries = usuarioQueries;
        _usuarioCommands = usuarioCommands;
        _sectorQueries = sectorQueries;
        _rolQueries = rolQueries;
        _passwordHasher = passwordHasher;
        _imagenPerfilStorage = imagenPerfilStorage;
        _notificacionCommands = notificacionCommands;
    }

    public async Task<UsuarioDetailsDto> CreateAsync(CreateUsuarioRequest request, int? actorUserId, CancellationToken cancellationToken)
    {
        ValidarCreate(request);

        await ValidarUnicidadAsync(request.NombreUsuario, request.Legajo, null, cancellationToken);
        var roles = await ObtenerRolesValidosAsync(request.RolIds, cancellationToken);
        var sectorId = await ValidarSectorSegunRolAsync(request.SectorId, roles, cancellationToken);
        var esJefe = roles.Any(rol => rol.Nombre == RoleNames.Jefe);

        var utcNow = DateTime.UtcNow;
        var usuario = new Usuario
        {
            NombreUsuario = request.NombreUsuario.Trim(),
            Nombre = request.Nombre.Trim(),
            Apellido = request.Apellido.Trim(),
            PasswordHash = _passwordHasher.Hash(request.Password),
            Legajo = request.Legajo.Trim(),
            SectorId = sectorId,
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

        if (sectorId.HasValue)
        {
            await _usuarioCommands.AddBossAssignmentsForEmployeeAsync(usuario.Id, sectorId.Value, utcNow, cancellationToken);

            if (esJefe)
            {
                await _usuarioCommands.AddEmployeeAssignmentsForBossAsync(usuario.Id, sectorId.Value, utcNow, cancellationToken);
            }
        }

        var jefesAsignados = await _usuarioQueries.GetActiveBossesByEmployeeAsync(usuario.Id, cancellationToken);
        await NotifyAsignacionEmpleadoModificadaAsync(usuario.Id, jefesAsignados.Select(jefe => jefe.Id), utcNow, cancellationToken);

        if (esJefe)
        {
            var empleadosAsignados = await _usuarioQueries.GetActiveEmployeesByBossAsync(usuario.Id, cancellationToken);
            await NotifyAsignacionJefeModificadaAsync(usuario.Id, empleadosAsignados.Select(empleado => empleado.Id), utcNow, cancellationToken);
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

        await ValidarUnicidadAsync(request.NombreUsuario, request.Legajo, id, cancellationToken);
        var roles = await ObtenerRolesValidosAsync(request.RolIds, cancellationToken);
        var sectorId = await ValidarSectorSegunRolAsync(request.SectorId, roles, cancellationToken);

        var utcNow = DateTime.UtcNow;
        var eraJefe = usuarioActual.Roles.Any(usuarioRol => usuarioRol.Activo && usuarioRol.Rol?.Nombre == RoleNames.Jefe);
        var esJefe = roles.Any(rol => rol.Nombre == RoleNames.Jefe);
        var esAdministrador = roles.Any(rol => rol.Nombre == RoleNames.Administrador);
        var cambioSector = usuarioActual.SectorId != sectorId;
        var jefesAntes = await _usuarioQueries.GetActiveBossesByEmployeeAsync(id, cancellationToken);
        var empleadosAntes = await _usuarioQueries.GetActiveEmployeesByBossAsync(id, cancellationToken);

        var usuario = new Usuario
        {
            Id = id,
            NombreUsuario = request.NombreUsuario.Trim(),
            Nombre = request.Nombre.Trim(),
            Apellido = request.Apellido.Trim(),
            Legajo = request.Legajo.Trim(),
            SectorId = sectorId,
            Activo = request.Activo,
            FechaModificacion = utcNow
        };

        await _usuarioCommands.UpdateAsync(usuario, roles.Select(rol => rol.Id).ToList(), actorUserId, utcNow, cancellationToken);

        if (cambioSector || !request.Activo || esAdministrador)
        {
            await _usuarioCommands.FinishActiveBossAssignmentsForEmployeeAsync(id, utcNow, cancellationToken);
        }

        if (request.Activo && cambioSector && sectorId.HasValue && !esAdministrador)
        {
            await _usuarioCommands.AddBossAssignmentsForEmployeeAsync(id, sectorId.Value, utcNow, cancellationToken);
        }

        if (esAdministrador || (eraJefe && (!esJefe || cambioSector || !request.Activo)))
        {
            await _usuarioCommands.FinishActiveAssignmentsForBossAsync(id, utcNow, cancellationToken);
        }

        if (request.Activo && esJefe && sectorId.HasValue && (!eraJefe || cambioSector))
        {
            await _usuarioCommands.AddEmployeeAssignmentsForBossAsync(id, sectorId.Value, utcNow, cancellationToken);
        }

        var jefesDespues = await _usuarioQueries.GetActiveBossesByEmployeeAsync(id, cancellationToken);
        var empleadosDespues = await _usuarioQueries.GetActiveEmployeesByBossAsync(id, cancellationToken);

        await NotifyUsuarioModificadoAsync(id, utcNow, cancellationToken);

        if (IdsChanged(jefesAntes.Select(jefe => jefe.Id), jefesDespues.Select(jefe => jefe.Id)))
        {
            await NotifyAsignacionEmpleadoModificadaAsync(id, jefesAntes.Concat(jefesDespues).Select(jefe => jefe.Id), utcNow, cancellationToken);
        }

        if (IdsChanged(empleadosAntes.Select(empleado => empleado.Id), empleadosDespues.Select(empleado => empleado.Id)))
        {
            await NotifyAsignacionJefeModificadaAsync(id, empleadosAntes.Concat(empleadosDespues).Select(empleado => empleado.Id), utcNow, cancellationToken);
        }

        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<UsuarioDetailsDto> GuardarImagenPerfilAsync(
        int id,
        int actorUserId,
        GuardarUsuarioImagenPerfilRequest? request,
        CancellationToken cancellationToken)
    {
        if (actorUserId != id)
        {
            throw new ForbiddenException("No puede modificar la imagen de perfil de otro usuario.");
        }

        var extension = await ValidarImagenPerfilAsync(request, cancellationToken);
        var usuarioActual = await _usuarioQueries.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.");

        UsuarioImagenPerfilGuardada imagenGuardada;
        await using (var stream = request!.OpenReadStream())
        {
            imagenGuardada = await _imagenPerfilStorage.SaveAsync(id, stream, extension, cancellationToken);
        }

        try
        {
            var utcNow = DateTime.UtcNow;
            await _usuarioCommands.UpdateImagenPerfilUrlAsync(id, imagenGuardada.Url, utcNow, cancellationToken);
            await NotifyUsuarioModificadoAsync(id, utcNow, cancellationToken);

            if (!string.Equals(usuarioActual.ImagenPerfilUrl, imagenGuardada.Url, StringComparison.OrdinalIgnoreCase))
            {
                await _imagenPerfilStorage.DeleteIfExistsAsync(usuarioActual.ImagenPerfilUrl, cancellationToken);
            }

            return await GetByIdAsync(id, cancellationToken);
        }
        catch
        {
            await _imagenPerfilStorage.DeleteIfExistsAsync(imagenGuardada.Url, CancellationToken.None);
            throw;
        }
    }

    public async Task EliminarImagenPerfilAsync(
        int id,
        int actorUserId,
        CancellationToken cancellationToken)
    {
        if (actorUserId != id)
        {
            throw new ForbiddenException("No puede eliminar la imagen de perfil de otro usuario.");
        }

        var usuarioActual = await _usuarioQueries.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.");

        if (string.IsNullOrWhiteSpace(usuarioActual.ImagenPerfilUrl))
        {
            return;
        }

        var utcNow = DateTime.UtcNow;
        await _usuarioCommands.UpdateImagenPerfilUrlAsync(id, null, utcNow, cancellationToken);
        await NotifyUsuarioModificadoAsync(id, utcNow, cancellationToken);
        await _imagenPerfilStorage.DeleteIfExistsAsync(usuarioActual.ImagenPerfilUrl, cancellationToken);
    }

    private static async Task<string> ValidarImagenPerfilAsync(GuardarUsuarioImagenPerfilRequest? request, CancellationToken cancellationToken)
    {
        if (request is null)
        {
            throw new ApplicationValidationException("Debe enviar una imagen en el campo archivo.");
        }

        if (request.LongitudBytes == 0)
        {
            throw new ApplicationValidationException("El archivo de imagen esta vacio.");
        }

        if (request.LongitudBytes > UsuarioImagenPerfilLimits.MaxBytes)
        {
            throw new ApplicationValidationException("La imagen de perfil no puede superar los 2 MB.");
        }

        var contentType = request.ContentType.Trim();
        if (!ImagenPerfilExtensions.TryGetValue(contentType, out var extension))
        {
            throw new ApplicationValidationException("El formato de imagen no es valido. Use JPG, PNG o WebP.");
        }

        await using var stream = request.OpenReadStream();
        if (!await TieneFirmaImagenValidaAsync(stream, contentType, cancellationToken))
        {
            throw new ApplicationValidationException("El contenido del archivo no coincide con una imagen permitida.");
        }

        return extension;
    }

    private static async Task<bool> TieneFirmaImagenValidaAsync(Stream stream, string contentType, CancellationToken cancellationToken)
    {
        var buffer = new byte[ImagenPerfilSignatureBytes];
        var bytesRead = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);

        return contentType.ToLowerInvariant() switch
        {
            "image/jpeg" or "image/jpg" => bytesRead >= 3 && buffer[0] == 0xFF && buffer[1] == 0xD8 && buffer[2] == 0xFF,
            "image/png" => bytesRead >= 8
                && buffer[0] == 0x89
                && buffer[1] == 0x50
                && buffer[2] == 0x4E
                && buffer[3] == 0x47
                && buffer[4] == 0x0D
                && buffer[5] == 0x0A
                && buffer[6] == 0x1A
                && buffer[7] == 0x0A,
            "image/webp" => bytesRead >= 12
                && buffer[0] == 0x52
                && buffer[1] == 0x49
                && buffer[2] == 0x46
                && buffer[3] == 0x46
                && buffer[8] == 0x57
                && buffer[9] == 0x45
                && buffer[10] == 0x42
                && buffer[11] == 0x50,
            _ => false
        };
    }

    public async Task SetActivoAsync(int id, bool activo, CancellationToken cancellationToken)
    {
        var usuario = await _usuarioQueries.GetByIdWithRolesAsync(id, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.");

        var utcNow = DateTime.UtcNow;
        var esAdministrador = usuario.Roles.Any(usuarioRol => usuarioRol.Activo && usuarioRol.Rol?.Nombre == RoleNames.Administrador);
        var esJefe = usuario.Roles.Any(usuarioRol => usuarioRol.Activo && usuarioRol.Rol?.Nombre == RoleNames.Jefe);
        var jefesAntes = await _usuarioQueries.GetActiveBossesByEmployeeAsync(id, cancellationToken);
        var empleadosAntes = await _usuarioQueries.GetActiveEmployeesByBossAsync(id, cancellationToken);

        if (activo && !esAdministrador && !usuario.SectorId.HasValue)
        {
            throw new BusinessRuleException("No se puede activar un usuario no administrador sin sector.");
        }

        await _usuarioCommands.SetActivoAsync(id, activo, utcNow, cancellationToken);

        if (activo)
        {
            if (esAdministrador)
            {
                await _usuarioCommands.FinishActiveBossAssignmentsForEmployeeAsync(id, utcNow, cancellationToken);
                await _usuarioCommands.FinishActiveAssignmentsForBossAsync(id, utcNow, cancellationToken);
            }
            else if (usuario.SectorId.HasValue)
            {
                await _usuarioCommands.AddBossAssignmentsForEmployeeAsync(id, usuario.SectorId.Value, utcNow, cancellationToken);

                if (esJefe)
                {
                    await _usuarioCommands.AddEmployeeAssignmentsForBossAsync(id, usuario.SectorId.Value, utcNow, cancellationToken);
                }
            }
        }
        else
        {
            await _usuarioCommands.FinishActiveBossAssignmentsForEmployeeAsync(id, utcNow, cancellationToken);
            await _usuarioCommands.FinishActiveAssignmentsForBossAsync(id, utcNow, cancellationToken);
        }

        var jefesDespues = await _usuarioQueries.GetActiveBossesByEmployeeAsync(id, cancellationToken);
        var empleadosDespues = await _usuarioQueries.GetActiveEmployeesByBossAsync(id, cancellationToken);

        await NotifyUsuarioModificadoAsync(id, utcNow, cancellationToken);

        if (IdsChanged(jefesAntes.Select(jefe => jefe.Id), jefesDespues.Select(jefe => jefe.Id)))
        {
            await NotifyAsignacionEmpleadoModificadaAsync(id, jefesAntes.Concat(jefesDespues).Select(jefe => jefe.Id), utcNow, cancellationToken);
        }

        if (IdsChanged(empleadosAntes.Select(empleado => empleado.Id), empleadosDespues.Select(empleado => empleado.Id)))
        {
            await NotifyAsignacionJefeModificadaAsync(id, empleadosAntes.Concat(empleadosDespues).Select(empleado => empleado.Id), utcNow, cancellationToken);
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

    private Task NotifyUsuarioModificadoAsync(int usuarioId, DateTime utcNow, CancellationToken cancellationToken)
    {
        return NotifyAsync(
            [usuarioId],
            TipoNotificacion.UsuarioModificado,
            "Usuario modificado",
            "Se modificaron datos de tu usuario.",
            nameof(Usuario),
            usuarioId,
            utcNow,
            cancellationToken);
    }

    private Task NotifyAsignacionEmpleadoModificadaAsync(int empleadoId, IEnumerable<int> jefeIds, DateTime utcNow, CancellationToken cancellationToken)
    {
        var relacionados = jefeIds.Distinct().ToList();
        if (relacionados.Count == 0)
        {
            return Task.CompletedTask;
        }

        return NotifyAsync(
            relacionados.Append(empleadoId),
            TipoNotificacion.AsignacionJefeModificada,
            "Asignacion de jefe modificada",
            "Se modifico una asignacion de jefe para un empleado.",
            nameof(Usuario),
            empleadoId,
            utcNow,
            cancellationToken);
    }

    private Task NotifyAsignacionJefeModificadaAsync(int jefeId, IEnumerable<int> empleadoIds, DateTime utcNow, CancellationToken cancellationToken)
    {
        var relacionados = empleadoIds.Distinct().ToList();
        if (relacionados.Count == 0)
        {
            return Task.CompletedTask;
        }

        return NotifyAsync(
            relacionados.Append(jefeId),
            TipoNotificacion.AsignacionJefeModificada,
            "Asignacion de jefe modificada",
            "Se modificaron empleados asignados a un jefe.",
            nameof(Usuario),
            jefeId,
            utcNow,
            cancellationToken);
    }

    private Task NotifyAsync(
        IEnumerable<int> usuarioDestinatarioIds,
        TipoNotificacion tipo,
        string titulo,
        string mensaje,
        string? entidadRelacionada,
        int? entidadRelacionadaId,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        var notificaciones = NotificacionFactory.CreateMany(
            usuarioDestinatarioIds,
            tipo,
            titulo,
            mensaje,
            entidadRelacionada,
            entidadRelacionadaId,
            utcNow);

        return _notificacionCommands.AddRangeAsync(notificaciones, cancellationToken);
    }

    private static bool IdsChanged(IEnumerable<int> before, IEnumerable<int> after)
    {
        return !before.ToHashSet().SetEquals(after);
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
        if (roleIdsUnicos.Count > 1)
        {
            throw new ApplicationValidationException("Un usuario no puede tener mas de un rol.");
        }

        var roles = await _rolQueries.GetByIdsAsync(roleIdsUnicos, cancellationToken);
        if (roles.Count != roleIdsUnicos.Count)
        {
            throw new ApplicationValidationException("Uno o más roles no existen.");
        }

        if (roles.Any(rol => !rol.Activo))
        {
            throw new BusinessRuleException("No se puede asignar un rol inactivo.");
        }

        return roles;
    }

    private async Task<int?> ValidarSectorSegunRolAsync(int? sectorId, IReadOnlyCollection<Rol> roles, CancellationToken cancellationToken)
    {
        var rol = roles.Single();
        if (rol.Nombre == RoleNames.Administrador)
        {
            if (sectorId.HasValue)
            {
                throw new ApplicationValidationException("Un usuario administrador no debe tener sector asignado.");
            }

            return null;
        }

        if (!sectorId.HasValue)
        {
            throw new ApplicationValidationException("Debe asignarse un sector para usuarios no administradores.");
        }

        var sector = await _sectorQueries.GetByIdAsync(sectorId.Value, cancellationToken)
            ?? throw new NotFoundException("Sector no encontrado.");

        if (!sector.Activo || sector.EliminadoLogicamente)
        {
            throw new BusinessRuleException("No se puede asignar un usuario a un sector inactivo.");
        }

        return sector.Id;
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
