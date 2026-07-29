using Domain.Entities;
using Infrastructure.Seeders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

internal sealed class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("Usuarios");
        builder.HasKey(usuario => usuario.Id);

        builder.Property(usuario => usuario.NombreUsuario)
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(usuario => usuario.Nombre)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(usuario => usuario.Apellido)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(usuario => usuario.ImagenPerfilUrl)
            .HasMaxLength(2048)
            .IsRequired(false);

        builder.Property(usuario => usuario.PasswordHash)
            .HasMaxLength(512)
            .IsRequired();

        builder.Property(usuario => usuario.Legajo)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(usuario => usuario.SectorId)
            .IsRequired(false);

        builder.Property(usuario => usuario.FechaCreacion).IsRequired();
        builder.Property(usuario => usuario.FechaModificacion).IsRequired();
        builder.Property(usuario => usuario.RowVersion).IsRowVersion();

        builder.HasIndex(usuario => usuario.NombreUsuario).IsUnique();
        builder.HasIndex(usuario => usuario.Legajo).IsUnique();

        builder.HasOne(usuario => usuario.Sector)
            .WithMany(sector => sector.Usuarios)
            .HasForeignKey(usuario => usuario.SectorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Seed();
    }
}
