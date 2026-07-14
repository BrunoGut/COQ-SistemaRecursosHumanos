using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

internal sealed class UsuarioJefeConfiguration : IEntityTypeConfiguration<UsuarioJefe>
{
    public void Configure(EntityTypeBuilder<UsuarioJefe> builder)
    {
        builder.ToTable("UsuarioJefes");
        builder.HasKey(usuarioJefe => usuarioJefe.Id);

        builder.Property(usuarioJefe => usuarioJefe.FechaDesde).IsRequired();

        builder.HasIndex(usuarioJefe => new { usuarioJefe.EmpleadoId, usuarioJefe.JefeId, usuarioJefe.Activo });

        builder.HasOne(usuarioJefe => usuarioJefe.Empleado)
            .WithMany(usuario => usuario.JefesAsignados)
            .HasForeignKey(usuarioJefe => usuarioJefe.EmpleadoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(usuarioJefe => usuarioJefe.Jefe)
            .WithMany(usuario => usuario.EmpleadosAsignados)
            .HasForeignKey(usuarioJefe => usuarioJefe.JefeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
