using Application.Common.Contracts;
using Application.Common.Exceptions;
using Application.Usuarios;
using Domain.Entities;

namespace Application.Sectores;

internal sealed class SectorService : ISectorService
{
    private readonly ISectorCommands _sectorCommands;
    private readonly ISectorQueries _sectorQueries;
    private readonly IUsuarioQueries _usuarioQueries;

    public SectorService(ISectorQueries sectorQueries, ISectorCommands sectorCommands, IUsuarioQueries usuarioQueries)
    {
        _sectorQueries = sectorQueries;
        _sectorCommands = sectorCommands;
        _usuarioQueries = usuarioQueries;
    }

    public async Task<SectorDto> CreateAsync(CreateSectorRequest request, CancellationToken cancellationToken)
    {
        ValidarNombre(request.Nombre);

        if (await _sectorQueries.ExistsByNombreAsync(request.Nombre.Trim(), null, cancellationToken))
        {
            throw new ConflictException("El nombre del sector ya existe.");
        }

        var utcNow = DateTime.UtcNow;
        var sector = new Sector
        {
            Nombre = request.Nombre.Trim(),
            Activo = true,
            FechaCreacion = utcNow,
            FechaModificacion = utcNow,
            EliminadoLogicamente = false
        };

        await _sectorCommands.AddAsync(sector, cancellationToken);
        return ToDto(sector);
    }

    public async Task<IReadOnlyCollection<SectorDto>> ListAsync(bool? activo, CancellationToken cancellationToken)
    {
        var sectores = await _sectorQueries.ListAsync(activo, cancellationToken);
        return sectores.Select(ToDto).ToList();
    }

    public async Task<SectorDetailsDto> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var sector = await _sectorQueries.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Sector no encontrado.");

        return new SectorDetailsDto(
            sector.Id,
            sector.Nombre,
            sector.Activo,
            await GetEmpleadosAsync(id, cancellationToken),
            await GetJefesAsync(id, cancellationToken));
    }

    public async Task<SectorDto> UpdateAsync(int id, UpdateSectorRequest request, CancellationToken cancellationToken)
    {
        ValidarNombre(request.Nombre);

        var sectorActual = await _sectorQueries.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Sector no encontrado.");

        if (await _sectorQueries.ExistsByNombreAsync(request.Nombre.Trim(), id, cancellationToken))
        {
            throw new ConflictException("El nombre del sector ya existe.");
        }

        var sector = new Sector
        {
            Id = id,
            Nombre = request.Nombre.Trim(),
            Activo = sectorActual.Activo,
            FechaCreacion = sectorActual.FechaCreacion,
            FechaModificacion = DateTime.UtcNow,
            EliminadoLogicamente = sectorActual.EliminadoLogicamente
        };

        await _sectorCommands.UpdateAsync(sector, cancellationToken);
        return ToDto(sector);
    }

    public async Task SetActivoAsync(int id, bool activo, CancellationToken cancellationToken)
    {
        _ = await _sectorQueries.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Sector no encontrado.");

        await _sectorCommands.SetActivoAsync(id, activo, DateTime.UtcNow, cancellationToken);
    }

    public async Task<IReadOnlyCollection<UsuarioSimpleDto>> GetEmpleadosAsync(int sectorId, CancellationToken cancellationToken)
    {
        return await _usuarioQueries.GetActiveEmployeesBySectorAsync(sectorId, cancellationToken);
    }

    public async Task<IReadOnlyCollection<UsuarioSimpleDto>> GetJefesAsync(int sectorId, CancellationToken cancellationToken)
    {
        return await _usuarioQueries.GetActiveBossesBySectorAsync(sectorId, cancellationToken);
    }

    private static SectorDto ToDto(Sector sector)
    {
        return new SectorDto(sector.Id, sector.Nombre, sector.Activo);
    }

    private static void ValidarNombre(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre))
        {
            throw new ApplicationValidationException("El nombre del sector es obligatorio.");
        }
    }
}
