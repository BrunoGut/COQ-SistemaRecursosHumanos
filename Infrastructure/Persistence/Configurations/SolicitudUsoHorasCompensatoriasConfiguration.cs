using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

internal sealed class SolicitudUsoHorasCompensatoriasConfiguration : IEntityTypeConfiguration<SolicitudUsoHorasCompensatorias>
{
    public void Configure(EntityTypeBuilder<SolicitudUsoHorasCompensatorias> builder)
    {
        builder.ToTable("SolicitudesUsoHorasCompensatorias");
        builder.HasKey(solicitud => solicitud.Id);

        builder.Property(solicitud => solicitud.Motivo)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(solicitud => solicitud.ObservacionesEmpleado)
            .HasMaxLength(1000);

        builder.Property(solicitud => solicitud.MotivoRechazo)
            .HasMaxLength(1000);

        builder.Property(solicitud => solicitud.MotivoCancelacion)
            .HasMaxLength(1000);

        builder.Property(solicitud => solicitud.FechaSolicitud).IsRequired();
        builder.Property(solicitud => solicitud.RowVersion).IsRowVersion();

        builder.HasIndex(solicitud => new { solicitud.EmpleadoId, solicitud.Fecha, solicitud.Estado });
        builder.HasIndex(solicitud => new { solicitud.SectorId, solicitud.Estado });
        builder.HasIndex(solicitud => solicitud.JefeResponsableId);
        builder.HasIndex(solicitud => solicitud.MovimientoBancoHorasId);

        builder.HasOne(solicitud => solicitud.Empleado)
            .WithMany()
            .HasForeignKey(solicitud => solicitud.EmpleadoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(solicitud => solicitud.Sector)
            .WithMany()
            .HasForeignKey(solicitud => solicitud.SectorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(solicitud => solicitud.JefeResponsable)
            .WithMany()
            .HasForeignKey(solicitud => solicitud.JefeResponsableId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(solicitud => solicitud.ResueltoPorUsuario)
            .WithMany()
            .HasForeignKey(solicitud => solicitud.ResueltoPorUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(solicitud => solicitud.CanceladoPorUsuario)
            .WithMany()
            .HasForeignKey(solicitud => solicitud.CanceladoPorUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(solicitud => solicitud.MovimientoBancoHoras)
            .WithMany()
            .HasForeignKey(solicitud => solicitud.MovimientoBancoHorasId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
