using Api.Domain.Common;
using Api.Domain.ValueObjects;

namespace Api.Domain.Entities;

public sealed class Usuario : Entity<Guid>
{
    // Constructor para EF Core
    private Usuario() { }

    public Usuario(Guid id, string nombre, string apellido, Email email)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ArgumentException("El nombre no puede estar vacío.", nameof(nombre));

        if (string.IsNullOrWhiteSpace(apellido))
            throw new ArgumentException("El apellido no puede estar vacío.", nameof(apellido));

        ArgumentNullException.ThrowIfNull(email);

        Id = id;
        Nombre = nombre;
        Apellido = apellido;
        Email = email;
    }

    public string Nombre { get; private set; } = null!;
    public string Apellido { get; private set; } = null!;
    public Email Email { get; private set; } = null!;
    public bool Eliminado { get; private set; } = false;

    public void ActualizarNombreYApellido(string nuevoNombre, string nuevoApellido)
    {
        if (string.IsNullOrWhiteSpace(nuevoNombre))
            throw new ArgumentException("El nombre no puede estar vacío.", nameof(nuevoNombre));

        if (string.IsNullOrWhiteSpace(nuevoApellido))
            throw new ArgumentException("El apellido no puede estar vacío.", nameof(nuevoApellido));

        Nombre = nuevoNombre;
        Apellido = nuevoApellido;
    }

    public void ActualizarEmail(Email nuevoEmail)
    {
        ArgumentNullException.ThrowIfNull(nuevoEmail);
        Email = nuevoEmail;
    }

    public void Eliminar()
    {
        Eliminado = true;
    }
}
