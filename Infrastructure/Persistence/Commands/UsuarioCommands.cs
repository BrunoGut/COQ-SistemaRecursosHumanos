using Application.Common.Contracts;
using Application.Common.Security;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Commands;

internal sealed class UsuarioCommands : IUsuarioCommands
{
    private readonly ApplicationDbContext _context;

    public UsuarioCommands(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Usuario usuario, IReadOnlyCollection<UsuarioRol> roles, CancellationToken cancellationToken)
    {
        await _context.Usuarios.AddAsync(usuario, cancellationToken);
        await _context.UsuarioRoles.AddRangeAsync(roles, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Usuario usuario, IReadOnlyCollection<int> activeRoleIds, int? actorUserId, DateTime utcNow, CancellationToken cancellationToken)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        var actual = await _context.Usuarios
            .Include(item => item.Roles)
            .FirstAsync(item => item.Id == usuario.Id, cancellationToken);

        actual.NombreUsuario = usuario.NombreUsuario;
        actual.Nombre = usuario.Nombre;
        actual.Apellido = usuario.Apellido;
        actual.Legajo = usuario.Legajo;
        actual.SectorId = usuario.SectorId;
        actual.Activo = usuario.Activo;
        actual.FechaModificacion = utcNow;

        var roleIds = activeRoleIds.ToHashSet();
        if (actual.Roles.Any(usuarioRol => usuarioRol.Activo && !roleIds.Contains(usuarioRol.RolId)))
        {
            foreach (var usuarioRol in actual.Roles.Where(usuarioRol => !roleIds.Contains(usuarioRol.RolId)))
            {
                usuarioRol.Activo = false;
            }

            await _context.SaveChangesAsync(cancellationToken);
        }

        SyncRoles(actual, activeRoleIds, actorUserId, utcNow);
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task UpdateImagenPerfilUrlAsync(int usuarioId, string? imagenPerfilUrl, DateTime utcNow, CancellationToken cancellationToken)
    {
        var usuario = await _context.Usuarios.FirstAsync(item => item.Id == usuarioId, cancellationToken);
        usuario.ImagenPerfilUrl = imagenPerfilUrl;
        usuario.FechaModificacion = utcNow;
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task SetActivoAsync(int usuarioId, bool activo, DateTime utcNow, CancellationToken cancellationToken)
    {
        var usuario = await _context.Usuarios.FirstAsync(item => item.Id == usuarioId, cancellationToken);
        usuario.Activo = activo;
        usuario.FechaModificacion = utcNow;
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task ChangePasswordAsync(int usuarioId, string passwordHash, DateTime utcNow, CancellationToken cancellationToken)
    {
        var usuario = await _context.Usuarios.FirstAsync(item => item.Id == usuarioId, cancellationToken);
        usuario.PasswordHash = passwordHash;
        usuario.FechaModificacion = utcNow;
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task AssignRoleAsync(int usuarioId, int rolId, int? actorUserId, DateTime utcNow, CancellationToken cancellationToken)
    {
        var usuario = await _context.Usuarios
            .Include(item => item.Roles)
            .FirstAsync(item => item.Id == usuarioId, cancellationToken);

        var usuarioRol = usuario.Roles.FirstOrDefault(item => item.RolId == rolId);
        if (usuarioRol is null)
        {
            usuario.Roles.Add(new UsuarioRol
            {
                UsuarioId = usuarioId,
                RolId = rolId,
                FechaAsignacion = utcNow,
                AsignadoPorUsuarioId = actorUserId,
                Activo = true
            });
        }
        else
        {
            usuarioRol.Activo = true;
            usuarioRol.FechaAsignacion = utcNow;
            usuarioRol.AsignadoPorUsuarioId = actorUserId;
        }

        usuario.FechaModificacion = utcNow;
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveRoleAsync(int usuarioId, int rolId, DateTime utcNow, CancellationToken cancellationToken)
    {
        var usuario = await _context.Usuarios
            .Include(item => item.Roles)
            .FirstAsync(item => item.Id == usuarioId, cancellationToken);

        var usuarioRol = usuario.Roles.FirstOrDefault(item => item.RolId == rolId);
        if (usuarioRol is not null)
        {
            usuarioRol.Activo = false;
            usuario.FechaModificacion = utcNow;
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task FinishActiveBossAssignmentsForEmployeeAsync(int empleadoId, DateTime utcNow, CancellationToken cancellationToken)
    {
        var relaciones = await _context.UsuarioJefes
            .Where(usuarioJefe => usuarioJefe.EmpleadoId == empleadoId && usuarioJefe.Activo)
            .ToListAsync(cancellationToken);

        foreach (var relacion in relaciones)
        {
            relacion.FechaHasta = utcNow;
            relacion.Activo = false;
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task FinishActiveAssignmentsForBossAsync(int jefeId, DateTime utcNow, CancellationToken cancellationToken)
    {
        var relaciones = await _context.UsuarioJefes
            .Where(usuarioJefe => usuarioJefe.JefeId == jefeId && usuarioJefe.Activo)
            .ToListAsync(cancellationToken);

        foreach (var relacion in relaciones)
        {
            relacion.FechaHasta = utcNow;
            relacion.Activo = false;
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task AddBossAssignmentsForEmployeeAsync(int empleadoId, int sectorId, DateTime utcNow, CancellationToken cancellationToken)
    {
        var jefeIds = await _context.Usuarios
            .AsNoTracking()
            .Where(usuario => usuario.Id != empleadoId && usuario.SectorId == sectorId && usuario.Activo && !usuario.EliminadoLogicamente)
            .Where(usuario => usuario.Roles.Any(usuarioRol => usuarioRol.Activo && usuarioRol.Rol != null && usuarioRol.Rol.Nombre == RoleNames.Jefe))
            .Select(usuario => usuario.Id)
            .ToListAsync(cancellationToken);

        var existentes = await _context.UsuarioJefes
            .AsNoTracking()
            .Where(usuarioJefe => usuarioJefe.EmpleadoId == empleadoId && usuarioJefe.Activo)
            .Select(usuarioJefe => usuarioJefe.JefeId)
            .ToListAsync(cancellationToken);

        foreach (var jefeId in jefeIds.Except(existentes))
        {
            await _context.UsuarioJefes.AddAsync(new UsuarioJefe
            {
                EmpleadoId = empleadoId,
                JefeId = jefeId,
                FechaDesde = utcNow,
                Activo = true
            }, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task AddEmployeeAssignmentsForBossAsync(int jefeId, int sectorId, DateTime utcNow, CancellationToken cancellationToken)
    {
        var empleadoIds = await _context.Usuarios
            .AsNoTracking()
            .Where(usuario => usuario.Id != jefeId && usuario.SectorId == sectorId && usuario.Activo && !usuario.EliminadoLogicamente)
            .Select(usuario => usuario.Id)
            .ToListAsync(cancellationToken);

        var existentes = await _context.UsuarioJefes
            .AsNoTracking()
            .Where(usuarioJefe => usuarioJefe.JefeId == jefeId && usuarioJefe.Activo)
            .Select(usuarioJefe => usuarioJefe.EmpleadoId)
            .ToListAsync(cancellationToken);

        foreach (var empleadoId in empleadoIds.Except(existentes))
        {
            await _context.UsuarioJefes.AddAsync(new UsuarioJefe
            {
                EmpleadoId = empleadoId,
                JefeId = jefeId,
                FechaDesde = utcNow,
                Activo = true
            }, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    private static void SyncRoles(Usuario usuario, IReadOnlyCollection<int> activeRoleIds, int? actorUserId, DateTime utcNow)
    {
        var roleIds = activeRoleIds.ToHashSet();

        foreach (var usuarioRol in usuario.Roles)
        {
            if (!roleIds.Contains(usuarioRol.RolId))
            {
                usuarioRol.Activo = false;
            }
        }

        foreach (var rolId in roleIds)
        {
            var usuarioRol = usuario.Roles.FirstOrDefault(item => item.RolId == rolId);
            if (usuarioRol is null)
            {
                usuario.Roles.Add(new UsuarioRol
                {
                    UsuarioId = usuario.Id,
                    RolId = rolId,
                    FechaAsignacion = utcNow,
                    AsignadoPorUsuarioId = actorUserId,
                    Activo = true
                });
            }
            else
            {
                usuarioRol.Activo = true;
                usuarioRol.FechaAsignacion = utcNow;
                usuarioRol.AsignadoPorUsuarioId = actorUserId;
            }
        }
    }
}
