using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

internal sealed class LiquidacionHoraExtraConfiguration : IEntityTypeConfiguration<LiquidacionHoraExtra>
{
    public void Configure(EntityTypeBuilder<LiquidacionHoraExtra> builder)
    {
        builder.ToTable("LiquidacionesHorasExtras");
        builder.HasKey(liquidacion => liquidacion.Id);

        builder.Property(liquidacion => liquidacion.Periodo)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(liquidacion => liquidacion.Observaciones)
            .HasMaxLength(1000);

        builder.Property(liquidacion => liquidacion.MotivoAnulacion)
            .HasMaxLength(1000);

        builder.Property(liquidacion => liquidacion.FechaCreacion).IsRequired();
        builder.Property(liquidacion => liquidacion.RowVersion).IsRowVersion();

        builder.HasIndex(liquidacion => new { liquidacion.EmpleadoId, liquidacion.Periodo });
        builder.HasIndex(liquidacion => new { liquidacion.Periodo, liquidacion.Estado });
        builder.HasIndex(liquidacion => new { liquidacion.Estado, liquidacion.FechaProcesamiento });
        builder.HasIndex(liquidacion => liquidacion.ProcesadoPorUsuarioId);

        builder.HasIndex(liquidacion => liquidacion.SolicitudHoraExtraId)
            .IsUnique()
            .HasFilter("[Estado] <> 3");

        builder.HasOne(liquidacion => liquidacion.SolicitudHoraExtra)
            .WithMany(solicitud => solicitud.LiquidacionesHorasExtras)
            .HasForeignKey(liquidacion => liquidacion.SolicitudHoraExtraId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(liquidacion => liquidacion.Empleado)
            .WithMany()
            .HasForeignKey(liquidacion => liquidacion.EmpleadoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(liquidacion => liquidacion.ProcesadoPorUsuario)
            .WithMany()
            .HasForeignKey(liquidacion => liquidacion.ProcesadoPorUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(liquidacion => liquidacion.CreadoPorUsuario)
            .WithMany()
            .HasForeignKey(liquidacion => liquidacion.CreadoPorUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(liquidacion => liquidacion.AnuladoPorUsuario)
            .WithMany()
            .HasForeignKey(liquidacion => liquidacion.AnuladoPorUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
