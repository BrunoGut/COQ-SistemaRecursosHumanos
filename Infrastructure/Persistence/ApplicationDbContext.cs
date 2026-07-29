using Application.Common.Contracts;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Infrastructure.Persistence;

public sealed class ApplicationDbContext : DbContext
{
    private readonly IAuditoriaContextAccessor? _auditoriaContext;

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        IAuditoriaContextAccessor? auditoriaContext = null)
        : base(options)
    {
        _auditoriaContext = auditoriaContext;
    }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Rol> Roles => Set<Rol>();
    public DbSet<UsuarioRol> UsuarioRoles => Set<UsuarioRol>();
    public DbSet<Sector> Sectores => Set<Sector>();
    public DbSet<UsuarioJefe> UsuarioJefes => Set<UsuarioJefe>();
    public DbSet<SolicitudHoraExtra> SolicitudesHorasExtras => Set<SolicitudHoraExtra>();
    public DbSet<HistorialSolicitudHoraExtra> HistorialSolicitudesHorasExtras => Set<HistorialSolicitudHoraExtra>();
    public DbSet<MovimientoBancoHoras> MovimientosBancoHoras => Set<MovimientoBancoHoras>();
    public DbSet<SolicitudUsoHorasCompensatorias> SolicitudesUsoHorasCompensatorias => Set<SolicitudUsoHorasCompensatorias>();
    public DbSet<HistorialSolicitudUsoHorasCompensatorias> HistorialSolicitudesUsoHorasCompensatorias => Set<HistorialSolicitudUsoHorasCompensatorias>();
    public DbSet<LiquidacionHoraExtra> LiquidacionesHorasExtras => Set<LiquidacionHoraExtra>();
    public DbSet<Notificacion> Notificaciones => Set<Notificacion>();
    public DbSet<Auditoria> Auditorias => Set<Auditoria>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var pendingAudits = AuditoriaChangeFactory.Create(ChangeTracker, _auditoriaContext);
        if (pendingAudits.Count == 0)
        {
            return await base.SaveChangesAsync(cancellationToken);
        }

        IDbContextTransaction? ownedTransaction = null;
        if (Database.IsRelational() && Database.CurrentTransaction is null)
        {
            ownedTransaction = await Database.BeginTransactionAsync(cancellationToken);
        }

        try
        {
            var affectedRows = await base.SaveChangesAsync(cancellationToken);
            Auditorias.AddRange(pendingAudits.Select(pending => pending.ToEntity()));
            await base.SaveChangesAsync(cancellationToken);

            if (ownedTransaction is not null)
            {
                await ownedTransaction.CommitAsync(cancellationToken);
            }

            return affectedRows;
        }
        catch
        {
            if (ownedTransaction is not null)
            {
                await ownedTransaction.RollbackAsync(CancellationToken.None);
            }

            throw;
        }
        finally
        {
            if (ownedTransaction is not null)
            {
                await ownedTransaction.DisposeAsync();
            }
        }
    }
}
