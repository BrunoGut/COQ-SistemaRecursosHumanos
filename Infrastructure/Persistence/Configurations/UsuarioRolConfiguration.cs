using Domain.Entities;
using Infrastructure.Seeders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

internal sealed class UsuarioRolConfiguration : IEntityTypeConfiguration<UsuarioRol>
{
    public void Configure(EntityTypeBuilder<UsuarioRol> builder)
    {
        builder.ToTable("UsuarioRoles");
        builder.HasKey(usuarioRol => new { usuarioRol.UsuarioId, usuarioRol.RolId });

        builder.Property(usuarioRol => usuarioRol.FechaAsignacion).IsRequired();

        builder.HasIndex(usuarioRol => usuarioRol.UsuarioId)
            .IsUnique()
            .HasFilter("[Activo] = 1");

        builder.HasOne(usuarioRol => usuarioRol.Usuario)
            .WithMany(usuario => usuario.Roles)
            .HasForeignKey(usuarioRol => usuarioRol.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(usuarioRol => usuarioRol.Rol)
            .WithMany(rol => rol.Usuarios)
            .HasForeignKey(usuarioRol => usuarioRol.RolId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(usuarioRol => usuarioRol.AsignadoPorUsuario)
            .WithMany()
            .HasForeignKey(usuarioRol => usuarioRol.AsignadoPorUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Seed();
    }
}
