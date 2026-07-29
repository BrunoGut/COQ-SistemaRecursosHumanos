using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

internal sealed class HistorialSolicitudHoraExtraConfiguration : IEntityTypeConfiguration<HistorialSolicitudHoraExtra>
{
    public void Configure(EntityTypeBuilder<HistorialSolicitudHoraExtra> builder)
    {
        builder.ToTable("HistorialSolicitudesHorasExtras");
        builder.HasKey(historial => historial.Id);

        builder.Property(historial => historial.FechaHora).IsRequired();
        builder.Property(historial => historial.Comentario).HasMaxLength(1000);

        builder.HasIndex(historial => new { historial.SolicitudHoraExtraId, historial.FechaHora });
        builder.HasIndex(historial => new { historial.RealizadoPorUsuarioId, historial.FechaHora });
        builder.HasIndex(historial => historial.Accion);
        builder.HasIndex(historial => historial.EstadoAnterior);
        builder.HasIndex(historial => historial.EstadoNuevo);

        builder.HasOne(historial => historial.SolicitudHoraExtra)
            .WithMany(solicitud => solicitud.Historial)
            .HasForeignKey(historial => historial.SolicitudHoraExtraId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(historial => historial.RealizadoPorUsuario)
            .WithMany()
            .HasForeignKey(historial => historial.RealizadoPorUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
