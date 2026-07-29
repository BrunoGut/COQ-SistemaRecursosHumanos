using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

internal sealed class NotificacionConfiguration : IEntityTypeConfiguration<Notificacion>
{
    public void Configure(EntityTypeBuilder<Notificacion> builder)
    {
        builder.ToTable("Notificaciones");
        builder.HasKey(notificacion => notificacion.Id);

        builder.Property(notificacion => notificacion.Titulo)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(notificacion => notificacion.Mensaje)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(notificacion => notificacion.EntidadRelacionada)
            .HasMaxLength(100);

        builder.Property(notificacion => notificacion.FechaCreacion).IsRequired();
        builder.Property(notificacion => notificacion.RowVersion).IsRowVersion();

        builder.HasIndex(notificacion => new { notificacion.UsuarioDestinatarioId, notificacion.FechaArchivado, notificacion.FechaCreacion });
        builder.HasIndex(notificacion => new { notificacion.UsuarioDestinatarioId, notificacion.FechaLectura });
        builder.HasIndex(notificacion => notificacion.Tipo);
        builder.HasIndex(notificacion => new { notificacion.EntidadRelacionada, notificacion.EntidadRelacionadaId });

        builder.HasOne(notificacion => notificacion.UsuarioDestinatario)
            .WithMany()
            .HasForeignKey(notificacion => notificacion.UsuarioDestinatarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
