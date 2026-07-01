using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using Shouldly;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Api.Application.Features.Usuarios.CrearUsuario;
using Api.Domain.ValueObjects;
using Api.Tests.Factories;

namespace Api.Tests.Features.Usuarios.Commands;

[TestFixture]
public class CrearUsuarioTests : IntegrationTestBase
{
    [Test]
    public async Task CrearUsuario_ConDatosValidos_DebeGuardarEnBaseDeDatos()
    {
        // Arrange
        var command = UsuarioTestDataFactory.GenerarCrearUsuarioCommand();

        // Act
        var usuarioId = await Sender.Send(command);

        // Assert
        usuarioId.ShouldNotBe(Guid.Empty);

        await ExecuteDbContextAsync(async dbContext =>
        {
            var usuario = await dbContext.Usuarios.FirstOrDefaultAsync(u => u.Id == usuarioId);
            
            usuario.ShouldNotBeNull();
            usuario.Nombre.ShouldBe(command.Nombre);
            usuario.Apellido.ShouldBe(command.Apellido);
            usuario.Email.Value.ShouldBe(command.Email.ToLowerInvariant().Trim());
        });
    }

    [Test]
    public async Task CrearUsuario_ConEmailDuplicado_DebeLanzarInvalidOperationException()
    {
        // Arrange
        var emailComun = "carlos.gomez@example.com";
        var command1 = UsuarioTestDataFactory.GenerarCrearUsuarioCommand(email: emailComun);
        var command2 = UsuarioTestDataFactory.GenerarCrearUsuarioCommand(email: emailComun);

        // Act & Assert
        await Sender.Send(command1);

        var ex = await Should.ThrowAsync<InvalidOperationException>(async () =>
        {
            await Sender.Send(command2);
        });

        ex.Message.ShouldContain("ya está registrado");
    }

    [Test]
    public async Task CrearUsuario_ConEmailDuplicado_PorHttp_DebeRetornar400BadRequest()
    {
        // Arrange
        var emailComun = "maria.lopez@example.com";
        var command1 = UsuarioTestDataFactory.GenerarCrearUsuarioCommand(email: emailComun);
        var command2 = UsuarioTestDataFactory.GenerarCrearUsuarioCommand(email: emailComun);

        await Sender.Send(command1);

        // Act
        var response = await Client.PostAsJsonAsync("/api/usuarios", command2);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var message = await response.Content.ReadAsStringAsync();
        message.ShouldContain("ya está registrado");
    }

    [Test]
    public async Task CrearUsuario_ConEmailInvalido_DebeLanzarValidationException()
    {
        // Arrange
        var command = UsuarioTestDataFactory.GenerarCrearUsuarioCommand(email: "email-invalido");

        // Act & Assert
        var ex = await Should.ThrowAsync<ValidationException>(async () =>
        {
            await Sender.Send(command);
        });

        ex.Errors.ShouldNotBeEmpty();
        ex.Errors.Any(e => e.PropertyName == "Email").ShouldBeTrue();
    }

    [Test]
    public async Task CrearUsuario_ConEmailInvalido_PorHttp_DebeRetornar400BadRequest()
    {
        // Arrange
        var command = UsuarioTestDataFactory.GenerarCrearUsuarioCommand(email: "email-invalido");

        // Act
        var response = await Client.PostAsJsonAsync("/api/usuarios", command);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var errors = await response.Content.ReadFromJsonAsync<List<string>>();
        errors.ShouldNotBeNull();
        errors.ShouldContain("El email no tiene un formato válido.");
    }

    [Test]
    public async Task CrearUsuario_ConNombreVacio_DebeLanzarValidationException()
    {
        // Arrange
        var command = UsuarioTestDataFactory.GenerarCrearUsuarioCommand(nombre: "");

        // Act & Assert
        var ex = await Should.ThrowAsync<ValidationException>(async () =>
        {
            await Sender.Send(command);
        });

        ex.Errors.Any(e => e.PropertyName == "Nombre").ShouldBeTrue();
    }

    [Test]
    public async Task CrearUsuario_ConApellidoVacio_DebeLanzarValidationException()
    {
        // Arrange
        var command = UsuarioTestDataFactory.GenerarCrearUsuarioCommand(apellido: "");

        // Act & Assert
        var ex = await Should.ThrowAsync<ValidationException>(async () =>
        {
            await Sender.Send(command);
        });

        ex.Errors.Any(e => e.PropertyName == "Apellido").ShouldBeTrue();
    }

    [Test]
    public async Task CrearUsuario_ConNombreYApellidoExcesivamenteLargos_DebeLanzarValidationException()
    {
        // Arrange
        var nombreLargo = new string('A', 101);
        var apellidoLargo = new string('B', 101);
        var command = UsuarioTestDataFactory.GenerarCrearUsuarioCommand(nombre: nombreLargo, apellido: apellidoLargo);

        // Act & Assert
        var ex = await Should.ThrowAsync<ValidationException>(async () =>
        {
            await Sender.Send(command);
        });

        ex.Errors.Any(e => e.PropertyName == "Nombre" && e.ErrorMessage.Contains("no puede superar los 100 caracteres")).ShouldBeTrue();
        ex.Errors.Any(e => e.PropertyName == "Apellido" && e.ErrorMessage.Contains("no puede superar los 100 caracteres")).ShouldBeTrue();
    }

    [Test]
    public async Task CrearUsuario_ConEmailConEspaciosYMayusculas_DebeNormalizarYGuardar()
    {
        // Arrange
        var command = UsuarioTestDataFactory.GenerarCrearUsuarioCommand(email: "  JUAN.PEREZ@Example.com   ");

        // Act
        var usuarioId = await Sender.Send(command);

        // Assert
        usuarioId.ShouldNotBe(Guid.Empty);

        await ExecuteDbContextAsync(async dbContext =>
        {
            var usuario = await dbContext.Usuarios.FirstOrDefaultAsync(u => u.Id == usuarioId);
            usuario.ShouldNotBeNull();
            usuario.Email.Value.ShouldBe("juan.perez@example.com");
        });
    }

    [Test]
    public async Task CrearUsuario_ConEmailDuplicadoPorEspaciosYMayusculas_DebeDetectarloYLanzarException()
    {
        // Arrange
        var command1 = UsuarioTestDataFactory.GenerarCrearUsuarioCommand(email: "juan.perez@example.com");
        var command2 = UsuarioTestDataFactory.GenerarCrearUsuarioCommand(email: "  JUAN.PEREZ@Example.com   ");

        await Sender.Send(command1);

        // Act & Assert
        var ex = await Should.ThrowAsync<InvalidOperationException>(async () =>
        {
            await Sender.Send(command2);
        });

        ex.Message.ShouldContain("ya está registrado");
    }

    [Test]
    public async Task CrearUsuario_PorHttp_DebeRetornar201CreatedYId()
    {
        // Arrange
        var command = UsuarioTestDataFactory.GenerarCrearUsuarioCommand();

        // Act
        var response = await Client.PostAsJsonAsync("/api/usuarios", command);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        
        var usuarioId = await response.Content.ReadFromJsonAsync<Guid>();
        usuarioId.ShouldNotBe(Guid.Empty);

        await ExecuteDbContextAsync(async dbContext =>
        {
            var existe = await dbContext.Usuarios.AnyAsync(u => u.Id == usuarioId);
            existe.ShouldBeTrue();
        });
    }
}
