using Bogus;
using Api.Application.Features.Usuarios.CrearUsuario;
using Api.Domain.Entities;
using Api.Domain.ValueObjects;

namespace Api.Tests.Factories;

public static class UsuarioTestDataFactory
{
    private static readonly Faker FakerInstance = new("es");

    public static CrearUsuarioCommand GenerarCrearUsuarioCommand(
        string? nombre = null, 
        string? apellido = null, 
        string? email = null)
    {
        return new CrearUsuarioCommand(
            nombre ?? FakerInstance.Name.FirstName(),
            apellido ?? FakerInstance.Name.LastName(),
            email ?? FakerInstance.Internet.Email()
        );
    }

    public static Usuario GenerarUsuarioEntidad(
        string? nombre = null, 
        string? apellido = null, 
        string? email = null)
    {
        return new Usuario(
            Guid.NewGuid(),
            nombre ?? FakerInstance.Name.FirstName(),
            apellido ?? FakerInstance.Name.LastName(),
            Email.From(email ?? FakerInstance.Internet.Email())
        );
    }
}
