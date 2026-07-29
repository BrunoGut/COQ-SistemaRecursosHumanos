using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

internal sealed class AuditoriaConfiguration : IEntityTypeConfiguration<Auditoria>
{
    public void Configure(EntityTypeBuilder<Auditoria> builder)
    {
        builder.ToTable("Auditorias");
        builder.HasKey(auditoria => auditoria.Id);

        builder.Property(auditoria => auditoria.Accion)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(auditoria => auditoria.Entidad)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(auditoria => auditoria.DatosAnteriores)
            .HasColumnType("nvarchar(max)");

        builder.Property(auditoria => auditoria.DatosNuevos)
            .HasColumnType("nvarchar(max)");

        builder.Property(auditoria => auditoria.FechaHoraUtc)
            .IsRequired();

        builder.Property(auditoria => auditoria.DireccionIp)
            .HasMaxLength(45);

        builder.Property(auditoria => auditoria.UserAgent)
            .HasMaxLength(512);

        builder.Property(auditoria => auditoria.Resultado)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(auditoria => auditoria.DetalleError)
            .HasMaxLength(2000);

        builder.HasIndex(auditoria => new { auditoria.UsuarioId, auditoria.FechaHoraUtc });
        builder.HasIndex(auditoria => auditoria.Accion);
        builder.HasIndex(auditoria => new { auditoria.Entidad, auditoria.EntidadId, auditoria.FechaHoraUtc });
        builder.HasIndex(auditoria => new { auditoria.Resultado, auditoria.FechaHoraUtc });
        builder.HasIndex(auditoria => auditoria.DireccionIp);
        builder.HasIndex(auditoria => auditoria.FechaHoraUtc);

        builder.HasOne(auditoria => auditoria.Usuario)
            .WithMany()
            .HasForeignKey(auditoria => auditoria.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
