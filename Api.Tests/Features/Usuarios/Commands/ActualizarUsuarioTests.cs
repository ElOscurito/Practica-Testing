using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using Shouldly;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Api.Application.Features.Usuarios.ActualizarUsuario;
using Api.Tests.Factories;

namespace Api.Tests.Features.Usuarios.Commands;

[TestFixture]
public class ActualizarUsuarioTests : IntegrationTestBase
{
    [Test]
    public async Task ActualizarUsuario_ConDatosValidos_DebeActualizarEnBaseDeDatos()
    {
        // Arrange
        var usuario = UsuarioTestDataFactory.GenerarUsuarioEntidad();
        await ExecuteDbContextAsync(async dbContext =>
        {
            dbContext.Usuarios.Add(usuario);
            await dbContext.SaveChangesAsync();
        });

        var command = new ActualizarUsuarioCommand(usuario.Id, "NuevoNombre", "NuevoApellido", "nuevo.email@example.com");

        // Act
        await Sender.Send(command);

        // Assert
        await ExecuteDbContextAsync(async dbContext =>
        {
            var usuarioActualizado = await dbContext.Usuarios.FirstOrDefaultAsync(u => u.Id == usuario.Id);
            usuarioActualizado.ShouldNotBeNull();
            usuarioActualizado.Nombre.ShouldBe("NuevoNombre");
            usuarioActualizado.Apellido.ShouldBe("NuevoApellido");
            usuarioActualizado.Email.Value.ShouldBe("nuevo.email@example.com");
        });
    }

    [Test]
    public async Task ActualizarUsuario_ConIdInexistente_DebeLanzarKeyNotFoundException()
    {
        // Arrange
        var idInexistente = Guid.NewGuid();
        var command = new ActualizarUsuarioCommand(idInexistente, "Nombre", "Apellido", "email@example.com");

        // Act & Assert
        var ex = await Should.ThrowAsync<KeyNotFoundException>(async () =>
        {
            await Sender.Send(command);
        });

        ex.Message.ShouldContain("no fue encontrado");
    }

    [Test]
    public async Task ActualizarUsuario_ConEmailDuplicado_DebeLanzarInvalidOperationException()
    {
        // Arrange
        var usuario1 = UsuarioTestDataFactory.GenerarUsuarioEntidad(email: "usuario1@example.com");
        var usuario2 = UsuarioTestDataFactory.GenerarUsuarioEntidad(email: "usuario2@example.com");

        await ExecuteDbContextAsync(async dbContext =>
        {
            dbContext.Usuarios.AddRange(usuario1, usuario2);
            await dbContext.SaveChangesAsync();
        });

        var command = new ActualizarUsuarioCommand(usuario1.Id, usuario1.Nombre, usuario1.Apellido, "usuario2@example.com");

        // Act & Assert
        var ex = await Should.ThrowAsync<InvalidOperationException>(async () =>
        {
            await Sender.Send(command);
        });

        ex.Message.ShouldContain("ya está registrado por otro usuario");
    }

    [Test]
    public async Task ActualizarUsuario_MismoEmail_DebePermitirActualizar()
    {
        // Arrange
        var usuario = UsuarioTestDataFactory.GenerarUsuarioEntidad(email: "usuario@example.com");
        await ExecuteDbContextAsync(async dbContext =>
        {
            dbContext.Usuarios.Add(usuario);
            await dbContext.SaveChangesAsync();
        });

        var command = new ActualizarUsuarioCommand(usuario.Id, "NombreCambiado", "ApellidoCambiado", "usuario@example.com");

        // Act
        await Sender.Send(command);

        // Assert
        await ExecuteDbContextAsync(async dbContext =>
        {
            var usuarioActualizado = await dbContext.Usuarios.FirstOrDefaultAsync(u => u.Id == usuario.Id);
            usuarioActualizado.ShouldNotBeNull();
            usuarioActualizado.Nombre.ShouldBe("NombreCambiado");
            usuarioActualizado.Apellido.ShouldBe("ApellidoCambiado");
            usuarioActualizado.Email.Value.ShouldBe("usuario@example.com");
        });
    }

    [Test]
    public async Task ActualizarUsuario_ConEmailInvalido_DebeLanzarValidationException()
    {
        // Arrange
        var command = new ActualizarUsuarioCommand(Guid.NewGuid(), "Nombre", "Apellido", "email-invalido");

        // Act & Assert
        var ex = await Should.ThrowAsync<ValidationException>(async () =>
        {
            await Sender.Send(command);
        });

        ex.Errors.Any(e => e.PropertyName == "Email").ShouldBeTrue();
    }

    [Test]
    public async Task ActualizarUsuario_PorHttp_ConDatosValidos_DebeRetornar204NoContent()
    {
        // Arrange
        var usuario = UsuarioTestDataFactory.GenerarUsuarioEntidad();
        await ExecuteDbContextAsync(async dbContext =>
        {
            dbContext.Usuarios.Add(usuario);
            await dbContext.SaveChangesAsync();
        });

        var command = new ActualizarUsuarioCommand(usuario.Id, "NombreHttp", "ApellidoHttp", "http@example.com");

        // Act
        var response = await Client.PutAsJsonAsync($"/api/usuarios/{usuario.Id}", command);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        await ExecuteDbContextAsync(async dbContext =>
        {
            var usuarioActualizado = await dbContext.Usuarios.FirstOrDefaultAsync(u => u.Id == usuario.Id);
            usuarioActualizado.ShouldNotBeNull();
            usuarioActualizado.Nombre.ShouldBe("NombreHttp");
        });
    }

    [Test]
    public async Task ActualizarUsuario_PorHttp_ConIdInexistente_DebeRetornar404NotFound()
    {
        // Arrange
        var idInexistente = Guid.NewGuid();
        var command = new ActualizarUsuarioCommand(idInexistente, "Nombre", "Apellido", "email@example.com");

        // Act
        var response = await Client.PutAsJsonAsync($"/api/usuarios/{idInexistente}", command);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task ActualizarUsuario_PorHttp_ConIdsDiferentes_DebeRetornar400BadRequest()
    {
        // Arrange
        var idRuta = Guid.NewGuid();
        var idCuerpo = Guid.NewGuid();
        var command = new ActualizarUsuarioCommand(idCuerpo, "Nombre", "Apellido", "email@example.com");

        // Act
        var response = await Client.PutAsJsonAsync($"/api/usuarios/{idRuta}", command);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var message = await response.Content.ReadAsStringAsync();
        message.ShouldContain("El ID de la ruta no coincide");
    }
}
