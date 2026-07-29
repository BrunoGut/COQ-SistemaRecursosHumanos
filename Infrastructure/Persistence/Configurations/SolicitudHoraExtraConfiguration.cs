using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

internal sealed class SolicitudHoraExtraConfiguration : IEntityTypeConfiguration<SolicitudHoraExtra>
{
    public void Configure(EntityTypeBuilder<SolicitudHoraExtra> builder)
    {
        builder.ToTable("SolicitudesHorasExtras");
        builder.HasKey(solicitud => solicitud.Id);

        builder.Property(solicitud => solicitud.DescripcionTareas)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(solicitud => solicitud.ObservacionesEmpleado)
            .HasMaxLength(1000);

        builder.Property(solicitud => solicitud.MotivoRechazoJefeSector)
            .HasMaxLength(1000);

        builder.Property(solicitud => solicitud.MotivoRechazoRrhh)
            .HasMaxLength(1000);

        builder.Property(solicitud => solicitud.MotivoCancelacion)
            .HasMaxLength(1000);

        builder.Property(solicitud => solicitud.FechaSolicitud).IsRequired();
        builder.Property(solicitud => solicitud.RowVersion).IsRowVersion();

        builder.HasIndex(solicitud => new { solicitud.EmpleadoId, solicitud.Fecha, solicitud.Estado });
        builder.HasIndex(solicitud => new { solicitud.SectorId, solicitud.Estado });
        builder.HasIndex(solicitud => new { solicitud.JefeSectorAprobadorId, solicitud.FechaAprobacionJefeSector });
        builder.HasIndex(solicitud => new { solicitud.UsuarioRrhhAprobadorId, solicitud.FechaAprobacionRrhh });

        builder.HasOne(solicitud => solicitud.Empleado)
            .WithMany()
            .HasForeignKey(solicitud => solicitud.EmpleadoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(solicitud => solicitud.Sector)
            .WithMany()
            .HasForeignKey(solicitud => solicitud.SectorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(solicitud => solicitud.JefeSectorAprobador)
            .WithMany()
            .HasForeignKey(solicitud => solicitud.JefeSectorAprobadorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(solicitud => solicitud.UsuarioRrhhAprobador)
            .WithMany()
            .HasForeignKey(solicitud => solicitud.UsuarioRrhhAprobadorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(solicitud => solicitud.CanceladoPorUsuario)
            .WithMany()
            .HasForeignKey(solicitud => solicitud.CanceladoPorUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(solicitud => solicitud.CumplimientoConfirmadoPorUsuario)
            .WithMany()
            .HasForeignKey(solicitud => solicitud.CumplimientoConfirmadoPorUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
