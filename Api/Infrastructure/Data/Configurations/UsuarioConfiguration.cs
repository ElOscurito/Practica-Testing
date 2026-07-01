using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Api.Domain.Entities;
using Api.Domain.ValueObjects;

namespace Api.Infrastructure.Data.Configurations;

public sealed class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("Usuarios");

        builder.HasKey(u => u.Id);

        builder.Property(u => u.Nombre)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(u => u.Apellido)
            .IsRequired()
            .HasMaxLength(100);

        // Configuración para el Objeto de Valor Email autogenerado con Vogen
        builder.Property(u => u.Email)
            .HasConversion(
                email => email.Value,
                value => Email.From(value))
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(u => u.Eliminado)
            .IsRequired()
            .HasDefaultValue(false);

        builder.HasQueryFilter(u => !u.Eliminado);

        builder.HasIndex(u => u.Email)
            .IsUnique()
            .HasFilter("Eliminado = 0");
    }
}
