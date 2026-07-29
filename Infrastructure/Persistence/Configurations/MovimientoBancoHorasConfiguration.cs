using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

internal sealed class MovimientoBancoHorasConfiguration : IEntityTypeConfiguration<MovimientoBancoHoras>
{
    public void Configure(EntityTypeBuilder<MovimientoBancoHoras> builder)
    {
        builder.ToTable("MovimientosBancoHoras");
        builder.HasKey(movimiento => movimiento.Id);

        builder.Property(movimiento => movimiento.Motivo)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(movimiento => movimiento.Observaciones)
            .HasMaxLength(1000);

        builder.Property(movimiento => movimiento.MotivoAnulacion)
            .HasMaxLength(1000);

        builder.Property(movimiento => movimiento.FechaMovimiento).IsRequired();
        builder.Property(movimiento => movimiento.FechaCreacion).IsRequired();

        builder.HasIndex(movimiento => new { movimiento.EmpleadoId, movimiento.FechaMovimiento });
        builder.HasIndex(movimiento => movimiento.TipoMovimiento);
        builder.HasIndex(movimiento => movimiento.Anulado);
        builder.HasIndex(movimiento => movimiento.SolicitudHoraExtraId);
        builder.HasIndex(movimiento => movimiento.SolicitudUsoHorasCompensatoriasId);
        builder.HasIndex(movimiento => movimiento.MovimientoRelacionadoId);

        builder.HasIndex(movimiento => new { movimiento.SolicitudHoraExtraId, movimiento.TipoMovimiento })
            .IsUnique()
            .HasFilter("[SolicitudHoraExtraId] IS NOT NULL AND [TipoMovimiento] = 1 AND [Anulado] = 0");

        builder.HasIndex(movimiento => new { movimiento.SolicitudUsoHorasCompensatoriasId, movimiento.TipoMovimiento })
            .IsUnique()
            .HasFilter("[SolicitudUsoHorasCompensatoriasId] IS NOT NULL AND [TipoMovimiento] = 2 AND [Anulado] = 0");

        builder.HasIndex(movimiento => movimiento.MovimientoRelacionadoId)
            .IsUnique()
            .HasFilter("[MovimientoRelacionadoId] IS NOT NULL AND [TipoMovimiento] = 5 AND [Anulado] = 0");

        builder.HasOne(movimiento => movimiento.Empleado)
            .WithMany()
            .HasForeignKey(movimiento => movimiento.EmpleadoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(movimiento => movimiento.SolicitudHoraExtra)
            .WithMany()
            .HasForeignKey(movimiento => movimiento.SolicitudHoraExtraId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(movimiento => movimiento.SolicitudUsoHorasCompensatorias)
            .WithMany()
            .HasForeignKey(movimiento => movimiento.SolicitudUsoHorasCompensatoriasId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(movimiento => movimiento.CreadoPorUsuario)
            .WithMany()
            .HasForeignKey(movimiento => movimiento.CreadoPorUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(movimiento => movimiento.AnuladoPorUsuario)
            .WithMany()
            .HasForeignKey(movimiento => movimiento.AnuladoPorUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(movimiento => movimiento.MovimientoRelacionado)
            .WithMany(movimiento => movimiento.MovimientosRelacionados)
            .HasForeignKey(movimiento => movimiento.MovimientoRelacionadoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
