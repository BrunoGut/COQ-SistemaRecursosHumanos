using Application.Common.Contracts;
using Application.Common.Security;
using Application.Usuarios;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Queries;

internal sealed class UsuarioQueries : IUsuarioQueries
{
    private readonly ApplicationDbContext _context;

    public UsuarioQueries(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<Usuario?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return _context.Usuarios
            .AsNoTracking()
            .FirstOrDefaultAsync(usuario => usuario.Id == id && !usuario.EliminadoLogicamente, cancellationToken);
    }

    public Task<Usuario?> GetByIdWithRolesAsync(int id, CancellationToken cancellationToken)
    {
        return _context.Usuarios
            .AsNoTracking()
            .Include(usuario => usuario.Sector)
            .Include(usuario => usuario.Roles)
            .ThenInclude(usuarioRol => usuarioRol.Rol)
            .FirstOrDefaultAsync(usuario => usuario.Id == id && !usuario.EliminadoLogicamente, cancellationToken);
    }

    public Task<Usuario?> GetByNombreUsuarioWithRolesAsync(string nombreUsuario, CancellationToken cancellationToken)
    {
        var nombreNormalizado = nombreUsuario.Trim();
        return _context.Usuarios
            .AsNoTracking()
            .Include(usuario => usuario.Sector)
            .Include(usuario => usuario.Roles)
            .ThenInclude(usuarioRol => usuarioRol.Rol)
            .FirstOrDefaultAsync(
                usuario => usuario.NombreUsuario == nombreNormalizado && !usuario.EliminadoLogicamente,
                cancellationToken);
    }

    public Task<bool> ExistsByNombreUsuarioAsync(string nombreUsuario, int? excludingId, CancellationToken cancellationToken)
    {
        var nombreNormalizado = nombreUsuario.Trim();
        return _context.Usuarios.AnyAsync(
            usuario => usuario.NombreUsuario == nombreNormalizado
                && !usuario.EliminadoLogicamente
                && (!excludingId.HasValue || usuario.Id != excludingId.Value),
            cancellationToken);
    }

    public Task<bool> ExistsByLegajoAsync(string legajo, int? excludingId, CancellationToken cancellationToken)
    {
        var legajoNormalizado = legajo.Trim();
        return _context.Usuarios.AnyAsync(
            usuario => usuario.Legajo == legajoNormalizado
                && !usuario.EliminadoLogicamente
                && (!excludingId.HasValue || usuario.Id != excludingId.Value),
            cancellationToken);
    }

    public async Task<List<UsuarioListItemDto>> ListAsync(UsuarioFilter filter, CancellationToken cancellationToken)
    {
        var query = _context.Usuarios
            .AsNoTracking()
            .Where(usuario => !usuario.EliminadoLogicamente);

        if (!string.IsNullOrWhiteSpace(filter.Nombre))
        {
            query = query.Where(usuario => usuario.Nombre.Contains(filter.Nombre.Trim()));
        }

        if (!string.IsNullOrWhiteSpace(filter.Apellido))
        {
            query = query.Where(usuario => usuario.Apellido.Contains(filter.Apellido.Trim()));
        }

        if (!string.IsNullOrWhiteSpace(filter.Legajo))
        {
            query = query.Where(usuario => usuario.Legajo.Contains(filter.Legajo.Trim()));
        }

        if (!string.IsNullOrWhiteSpace(filter.NombreUsuario))
        {
            query = query.Where(usuario => usuario.NombreUsuario.Contains(filter.NombreUsuario.Trim()));
        }

        if (filter.SectorId.HasValue)
        {
            query = query.Where(usuario => usuario.SectorId == filter.SectorId.Value);
        }

        if (filter.RolId.HasValue)
        {
            query = query.Where(usuario => usuario.Roles.Any(usuarioRol => usuarioRol.RolId == filter.RolId.Value && usuarioRol.Activo));
        }

        if (filter.Activo.HasValue)
        {
            query = query.Where(usuario => usuario.Activo == filter.Activo.Value);
        }

        return await query
            .OrderBy(usuario => usuario.Apellido)
            .ThenBy(usuario => usuario.Nombre)
            .Select(usuario => new UsuarioListItemDto(
                usuario.Id,
                usuario.NombreUsuario,
                usuario.Nombre,
                usuario.Apellido,
                usuario.ImagenPerfilUrl,
                usuario.Legajo,
                usuario.Activo,
                usuario.SectorId,
                usuario.Sector == null ? null : usuario.Sector.Nombre,
                usuario.Roles
                    .Where(usuarioRol => usuarioRol.Activo && usuarioRol.Rol != null)
                    .Select(usuarioRol => usuarioRol.Rol!.Nombre)
                    .OrderBy(nombre => nombre)
                    .ToList()))
            .ToListAsync(cancellationToken);
    }

    public async Task<UsuarioDetailsDto?> GetDetailsAsync(int id, CancellationToken cancellationToken)
    {
        var usuario = await _context.Usuarios
            .AsNoTracking()
            .Where(usuario => usuario.Id == id && !usuario.EliminadoLogicamente)
            .Select(usuario => new
            {
                usuario.Id,
                usuario.NombreUsuario,
                usuario.Nombre,
                usuario.Apellido,
                usuario.ImagenPerfilUrl,
                usuario.Legajo,
                usuario.Activo,
                usuario.SectorId,
                Sector = usuario.Sector == null ? null : usuario.Sector.Nombre,
                Roles = usuario.Roles
                    .Where(usuarioRol => usuarioRol.Activo && usuarioRol.Rol != null)
                    .Select(usuarioRol => usuarioRol.Rol!.Nombre)
                    .OrderBy(nombre => nombre)
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (usuario is null)
        {
            return null;
        }

        return new UsuarioDetailsDto(
            usuario.Id,
            usuario.NombreUsuario,
            usuario.Nombre,
            usuario.Apellido,
            usuario.ImagenPerfilUrl,
            usuario.Legajo,
            usuario.Activo,
            usuario.SectorId,
            usuario.Sector,
            usuario.Roles,
            await GetActiveBossesByEmployeeAsync(id, cancellationToken));
    }

    public Task<List<UsuarioSimpleDto>> GetActiveUsersByRoleNameAsync(string roleName, CancellationToken cancellationToken)
    {
        var roleNameNormalizado = roleName.Trim();
        return _context.Usuarios
            .AsNoTracking()
            .Where(usuario => usuario.Activo && !usuario.EliminadoLogicamente)
            .Where(usuario => usuario.Roles.Any(usuarioRol =>
                usuarioRol.Activo &&
                usuarioRol.Rol != null &&
                usuarioRol.Rol.Nombre == roleNameNormalizado))
            .OrderBy(usuario => usuario.Apellido)
            .ThenBy(usuario => usuario.Nombre)
            .Select(usuario => ToSimpleDto(usuario))
            .ToListAsync(cancellationToken);
    }

    public Task<List<UsuarioSimpleDto>> GetActiveBossesByEmployeeAsync(int empleadoId, CancellationToken cancellationToken)
    {
        return _context.UsuarioJefes
            .AsNoTracking()
            .Where(usuarioJefe => usuarioJefe.EmpleadoId == empleadoId && usuarioJefe.Activo)
            .Where(usuarioJefe => usuarioJefe.Jefe != null && usuarioJefe.Jefe.Activo && !usuarioJefe.Jefe.EliminadoLogicamente)
            .OrderBy(usuarioJefe => usuarioJefe.Jefe!.Apellido)
            .ThenBy(usuarioJefe => usuarioJefe.Jefe!.Nombre)
            .Select(usuarioJefe => ToSimpleDto(usuarioJefe.Jefe!))
            .ToListAsync(cancellationToken);
    }

    public Task<List<UsuarioSimpleDto>> GetActiveEmployeesByBossAsync(int jefeId, CancellationToken cancellationToken)
    {
        return _context.UsuarioJefes
            .AsNoTracking()
            .Where(usuarioJefe => usuarioJefe.JefeId == jefeId && usuarioJefe.Activo)
            .Where(usuarioJefe => usuarioJefe.Empleado != null && usuarioJefe.Empleado.Activo && !usuarioJefe.Empleado.EliminadoLogicamente)
            .OrderBy(usuarioJefe => usuarioJefe.Empleado!.Apellido)
            .ThenBy(usuarioJefe => usuarioJefe.Empleado!.Nombre)
            .Select(usuarioJefe => ToSimpleDto(usuarioJefe.Empleado!))
            .ToListAsync(cancellationToken);
    }

    public Task<List<UsuarioSimpleDto>> GetActiveEmployeesBySectorAsync(int sectorId, CancellationToken cancellationToken)
    {
        return _context.Usuarios
            .AsNoTracking()
            .Where(usuario => usuario.SectorId == sectorId && usuario.Activo && !usuario.EliminadoLogicamente)
            .Where(usuario => !usuario.Roles.Any(usuarioRol => usuarioRol.Activo && usuarioRol.Rol != null && usuarioRol.Rol.Nombre == RoleNames.Jefe))
            .OrderBy(usuario => usuario.Apellido)
            .ThenBy(usuario => usuario.Nombre)
            .Select(usuario => ToSimpleDto(usuario))
            .ToListAsync(cancellationToken);
    }

    public Task<List<UsuarioSimpleDto>> GetActiveBossesBySectorAsync(int sectorId, CancellationToken cancellationToken)
    {
        return _context.Usuarios
            .AsNoTracking()
            .Where(usuario => usuario.SectorId == sectorId && usuario.Activo && !usuario.EliminadoLogicamente)
            .Where(usuario => usuario.Roles.Any(usuarioRol => usuarioRol.Activo && usuarioRol.Rol != null && usuarioRol.Rol.Nombre == RoleNames.Jefe))
            .OrderBy(usuario => usuario.Apellido)
            .ThenBy(usuario => usuario.Nombre)
            .Select(usuario => ToSimpleDto(usuario))
            .ToListAsync(cancellationToken);
    }

    private static UsuarioSimpleDto ToSimpleDto(Usuario usuario)
    {
        return new UsuarioSimpleDto(usuario.Id, usuario.NombreUsuario, usuario.Nombre, usuario.Apellido, usuario.ImagenPerfilUrl, usuario.Legajo);
    }
}
