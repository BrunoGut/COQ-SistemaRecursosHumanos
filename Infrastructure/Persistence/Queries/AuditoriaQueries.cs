using Application.Auditoria;
using Application.Common.Contracts;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Queries;

internal sealed class AuditoriaQueries : IAuditoriaQueries
{
    private readonly ApplicationDbContext _context;

    public AuditoriaQueries(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<List<AuditoriaListItemDto>> ListAsync(
        AuditoriaFilter filter,
        IReadOnlyCollection<string>? entidadesPermitidas,
        int registrosOmitidos,
        int maxRegistros,
        CancellationToken cancellationToken)
    {
        return ApplyAllowedEntities(ApplyFilters(_context.Auditorias.AsNoTracking(), filter), entidadesPermitidas)
            .OrderByDescending(auditoria => auditoria.FechaHoraUtc)
            .ThenByDescending(auditoria => auditoria.Id)
            .Skip(registrosOmitidos)
            .Take(maxRegistros)
            .Select(auditoria => new AuditoriaListItemDto(
                auditoria.Id,
                auditoria.UsuarioId,
                auditoria.Usuario == null ? null : auditoria.Usuario.NombreUsuario,
                auditoria.Accion,
                auditoria.Entidad,
                auditoria.EntidadId,
                auditoria.FechaHoraUtc,
                auditoria.Resultado,
                auditoria.DireccionIp))
            .ToListAsync(cancellationToken);
    }

    public Task<AuditoriaDetailsDto?> GetDetailsByIdAsync(
        int id,
        IReadOnlyCollection<string>? entidadesPermitidas,
        CancellationToken cancellationToken)
    {
        return ApplyAllowedEntities(_context.Auditorias.AsNoTracking(), entidadesPermitidas)
            .Where(auditoria => auditoria.Id == id)
            .Select(auditoria => new AuditoriaDetailsDto(
                auditoria.Id,
                auditoria.UsuarioId,
                auditoria.Usuario == null ? null : auditoria.Usuario.NombreUsuario,
                auditoria.Accion,
                auditoria.Entidad,
                auditoria.EntidadId,
                auditoria.DatosAnteriores,
                auditoria.DatosNuevos,
                auditoria.FechaHoraUtc,
                auditoria.DireccionIp,
                auditoria.UserAgent,
                auditoria.Resultado,
                auditoria.DetalleError))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<List<AuditoriaListItemDto>> ListByEntityAsync(
        string entidad,
        int entidadId,
        IReadOnlyCollection<string>? entidadesPermitidas,
        int registrosOmitidos,
        int maxRegistros,
        CancellationToken cancellationToken)
    {
        return ApplyAllowedEntities(_context.Auditorias.AsNoTracking(), entidadesPermitidas)
            .Where(auditoria => auditoria.Entidad == entidad && auditoria.EntidadId == entidadId)
            .OrderByDescending(auditoria => auditoria.FechaHoraUtc)
            .ThenByDescending(auditoria => auditoria.Id)
            .Skip(registrosOmitidos)
            .Take(maxRegistros)
            .Select(auditoria => new AuditoriaListItemDto(
                auditoria.Id,
                auditoria.UsuarioId,
                auditoria.Usuario == null ? null : auditoria.Usuario.NombreUsuario,
                auditoria.Accion,
                auditoria.Entidad,
                auditoria.EntidadId,
                auditoria.FechaHoraUtc,
                auditoria.Resultado,
                auditoria.DireccionIp))
            .ToListAsync(cancellationToken);
    }

    public Task<List<AuditoriaExportItemDto>> ExportAsync(
        AuditoriaFilter filter,
        IReadOnlyCollection<string>? entidadesPermitidas,
        int maxRegistros,
        CancellationToken cancellationToken)
    {
        return ApplyAllowedEntities(ApplyFilters(_context.Auditorias.AsNoTracking(), filter), entidadesPermitidas)
            .OrderByDescending(auditoria => auditoria.FechaHoraUtc)
            .ThenByDescending(auditoria => auditoria.Id)
            .Take(maxRegistros)
            .Select(auditoria => new AuditoriaExportItemDto(
                auditoria.Id,
                auditoria.UsuarioId,
                auditoria.Usuario == null ? null : auditoria.Usuario.NombreUsuario,
                auditoria.Accion,
                auditoria.Entidad,
                auditoria.EntidadId,
                auditoria.DatosAnteriores,
                auditoria.DatosNuevos,
                auditoria.FechaHoraUtc,
                auditoria.DireccionIp,
                auditoria.UserAgent,
                auditoria.Resultado,
                auditoria.DetalleError))
            .ToListAsync(cancellationToken);
    }

    private static IQueryable<Auditoria> ApplyFilters(IQueryable<Auditoria> query, AuditoriaFilter filter)
    {
        if (filter.UsuarioId.HasValue)
        {
            query = query.Where(auditoria => auditoria.UsuarioId == filter.UsuarioId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Accion))
        {
            var accion = filter.Accion.Trim();
            query = query.Where(auditoria => auditoria.Accion == accion);
        }

        if (!string.IsNullOrWhiteSpace(filter.Entidad))
        {
            var entidad = filter.Entidad.Trim();
            query = query.Where(auditoria => auditoria.Entidad == entidad);
        }

        if (filter.EntidadId.HasValue)
        {
            query = query.Where(auditoria => auditoria.EntidadId == filter.EntidadId.Value);
        }

        if (filter.FechaDesdeUtc.HasValue)
        {
            query = query.Where(auditoria => auditoria.FechaHoraUtc >= filter.FechaDesdeUtc.Value);
        }

        if (filter.FechaHastaUtc.HasValue)
        {
            query = query.Where(auditoria => auditoria.FechaHoraUtc <= filter.FechaHastaUtc.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Resultado))
        {
            var resultado = filter.Resultado.Trim();
            query = query.Where(auditoria => auditoria.Resultado == resultado);
        }

        if (!string.IsNullOrWhiteSpace(filter.DireccionIp))
        {
            var direccionIp = filter.DireccionIp.Trim();
            query = query.Where(auditoria => auditoria.DireccionIp == direccionIp);
        }

        return query;
    }

    private static IQueryable<Auditoria> ApplyAllowedEntities(IQueryable<Auditoria> query, IReadOnlyCollection<string>? entidadesPermitidas)
    {
        if (entidadesPermitidas is null)
        {
            return query;
        }

        return query.Where(auditoria => entidadesPermitidas.Contains(auditoria.Entidad));
    }
}
