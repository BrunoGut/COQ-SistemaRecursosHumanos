using Application.Common.Contracts;
using Application.Common.Exceptions;
using Application.Common.Security;
using Application.Notificaciones;
using Domain.Entities;
using Domain.Enums;

namespace Application.Roles;

internal sealed class RoleService : IRoleService
{
    private const int NombreMaxLength = 50;
    private readonly IRolCommands _rolCommands;
    private readonly IRolQueries _rolQueries;
    private readonly INotificacionCommands _notificacionCommands;
    private readonly IUsuarioCommands _usuarioCommands;
    private readonly IUsuarioQueries _usuarioQueries;

    public RoleService(
        IRolQueries rolQueries,
        IRolCommands rolCommands,
        IUsuarioQueries usuarioQueries,
        IUsuarioCommands usuarioCommands,
        INotificacionCommands notificacionCommands)
    {
        _rolQueries = rolQueries;
        _rolCommands = rolCommands;
        _usuarioQueries = usuarioQueries;
        _usuarioCommands = usuarioCommands;
        _notificacionCommands = notificacionCommands;
    }

    public async Task<RoleDto> CreateAsync(CreateRoleRequest request, CancellationToken cancellationToken)
    {
        ValidarNombre(request.Nombre);

        var nombre = request.Nombre.Trim();
        if (await _rolQueries.ExistsByNombreAsync(nombre, null, cancellationToken))
        {
            throw new ConflictException("El nombre del rol ya existe.");
        }

        var rol = new Rol
        {
            Nombre = nombre,
            Activo = true
        };

        await _rolCommands.AddAsync(rol, cancellationToken);
        return ToDto(rol);
    }

    public async Task<IReadOnlyCollection<RoleDto>> ListAsync(bool? activo, CancellationToken cancellationToken)
    {
        var roles = await _rolQueries.ListAsync(activo, cancellationToken);
        return roles.Select(ToDto).ToList();
    }

    public async Task<RoleDto> UpdateAsync(int id, UpdateRoleRequest request, CancellationToken cancellationToken)
    {
        ValidarNombre(request.Nombre);

        var rol = await _rolQueries.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Rol no encontrado.");

        var nombre = request.Nombre.Trim();
        if (await _rolQueries.ExistsByNombreAsync(nombre, id, cancellationToken))
        {
            throw new ConflictException("El nombre del rol ya existe.");
        }

        await _rolCommands.UpdateAsync(id, nombre, cancellationToken);
        rol.Nombre = nombre;
        return ToDto(rol);
    }

    public async Task SetActivoAsync(int id, bool activo, CancellationToken cancellationToken)
    {
        _ = await _rolQueries.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Rol no encontrado.");

        await _rolCommands.SetActivoAsync(id, activo, cancellationToken);
    }

    public async Task AssignRoleAsync(int usuarioId, int rolId, int? actorUserId, CancellationToken cancellationToken)
    {
        var usuario = await _usuarioQueries.GetByIdWithRolesAsync(usuarioId, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.");

        var rol = await _rolQueries.GetByIdAsync(rolId, cancellationToken)
            ?? throw new NotFoundException("Rol no encontrado.");

        if (!rol.Activo)
        {
            throw new BusinessRuleException("No se puede asignar un rol inactivo.");
        }

        var activeRoles = usuario.Roles
            .Where(usuarioRol => usuarioRol.Activo && usuarioRol.Rol is not null)
            .ToList();

        if (activeRoles.Any(usuarioRol => usuarioRol.RolId != rolId))
        {
            throw new ApplicationValidationException("Un usuario no puede tener mas de un rol.");
        }

        if (rol.Nombre == RoleNames.Administrador && usuario.SectorId.HasValue)
        {
            throw new ApplicationValidationException("Un usuario administrador no debe tener sector asignado.");
        }

        if (rol.Nombre != RoleNames.Administrador && !usuario.SectorId.HasValue)
        {
            throw new ApplicationValidationException("Debe asignarse un sector para usuarios no administradores.");
        }

        var utcNow = DateTime.UtcNow;
        var eraJefe = usuario.Roles.Any(usuarioRol => usuarioRol.Activo && usuarioRol.Rol?.Nombre == RoleNames.Jefe);
        var empleadosAntes = await _usuarioQueries.GetActiveEmployeesByBossAsync(usuarioId, cancellationToken);

        await _usuarioCommands.AssignRoleAsync(usuarioId, rolId, actorUserId, utcNow, cancellationToken);

        if (!eraJefe && rol.Nombre == RoleNames.Jefe && usuario.Activo)
        {
            await _usuarioCommands.AddEmployeeAssignmentsForBossAsync(usuarioId, usuario.SectorId!.Value, utcNow, cancellationToken);
        }

        var empleadosDespues = await _usuarioQueries.GetActiveEmployeesByBossAsync(usuarioId, cancellationToken);
        await NotifyUsuarioModificadoAsync(usuarioId, utcNow, cancellationToken);

        if (IdsChanged(empleadosAntes.Select(empleado => empleado.Id), empleadosDespues.Select(empleado => empleado.Id)))
        {
            await NotifyAsignacionJefeModificadaAsync(usuarioId, empleadosAntes.Concat(empleadosDespues).Select(empleado => empleado.Id), utcNow, cancellationToken);
        }
    }

    public async Task RemoveRoleAsync(int usuarioId, int rolId, CancellationToken cancellationToken)
    {
        _ = await _usuarioQueries.GetByIdWithRolesAsync(usuarioId, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.");

        var rol = await _rolQueries.GetByIdAsync(rolId, cancellationToken)
            ?? throw new NotFoundException("Rol no encontrado.");

        var utcNow = DateTime.UtcNow;
        var empleadosAntes = await _usuarioQueries.GetActiveEmployeesByBossAsync(usuarioId, cancellationToken);
        await _usuarioCommands.RemoveRoleAsync(usuarioId, rolId, utcNow, cancellationToken);

        if (rol.Nombre == RoleNames.Jefe)
        {
            await _usuarioCommands.FinishActiveAssignmentsForBossAsync(usuarioId, utcNow, cancellationToken);
        }

        var empleadosDespues = await _usuarioQueries.GetActiveEmployeesByBossAsync(usuarioId, cancellationToken);
        await NotifyUsuarioModificadoAsync(usuarioId, utcNow, cancellationToken);

        if (IdsChanged(empleadosAntes.Select(empleado => empleado.Id), empleadosDespues.Select(empleado => empleado.Id)))
        {
            await NotifyAsignacionJefeModificadaAsync(usuarioId, empleadosAntes.Concat(empleadosDespues).Select(empleado => empleado.Id), utcNow, cancellationToken);
        }
    }

    public async Task<IReadOnlyCollection<RoleDto>> GetUserRolesAsync(int usuarioId, CancellationToken cancellationToken)
    {
        var usuario = await _usuarioQueries.GetByIdWithRolesAsync(usuarioId, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.");

        return usuario.Roles
            .Where(usuarioRol => usuarioRol.Activo && usuarioRol.Rol is not null)
            .Select(usuarioRol => new RoleDto(usuarioRol.RolId, usuarioRol.Rol!.Nombre, usuarioRol.Rol.Activo))
            .OrderBy(rol => rol.Nombre)
            .ToList();
    }

    private Task NotifyUsuarioModificadoAsync(int usuarioId, DateTime utcNow, CancellationToken cancellationToken)
    {
        return NotifyAsync(
            [usuarioId],
            TipoNotificacion.UsuarioModificado,
            "Usuario modificado",
            "Se modificaron roles de tu usuario.",
            nameof(Usuario),
            usuarioId,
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

    private static RoleDto ToDto(Rol rol)
    {
        return new RoleDto(rol.Id, rol.Nombre, rol.Activo);
    }

    private static void ValidarNombre(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre))
        {
            throw new ApplicationValidationException("El nombre del rol es obligatorio.");
        }

        if (nombre.Trim().Length > NombreMaxLength)
        {
            throw new ApplicationValidationException($"El nombre del rol no puede superar los {NombreMaxLength} caracteres.");
        }
    }
}
