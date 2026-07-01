using System.Net;
using NUnit.Framework;
using Shouldly;
using Microsoft.EntityFrameworkCore;
using Api.Application.Features.Usuarios.EliminarUsuario;
using Api.Application.Features.Usuarios.CrearUsuario;
using Api.Tests.Factories;

namespace Api.Tests.Features.Usuarios.Commands;

[TestFixture]
public class EliminarUsuarioTests : IntegrationTestBase
{
    [Test]
    public async Task EliminarUsuario_ConIdExistente_DebeHacerSoftDeleteEnBaseDeDatos()
    {
        // Arrange
        var usuario = UsuarioTestDataFactory.GenerarUsuarioEntidad();
        await ExecuteDbContextAsync(async dbContext =>
        {
            dbContext.Usuarios.Add(usuario);
            await dbContext.SaveChangesAsync();
        });

        var command = new EliminarUsuarioCommand(usuario.Id);

        // Act
        await Sender.Send(command);

        // Assert
        await ExecuteDbContextAsync(async dbContext =>
        {
            // Con los filtros globales activos, no debe aparecer en la consulta estándar
            var usuarioNormal = await dbContext.Usuarios.FirstOrDefaultAsync(u => u.Id == usuario.Id);
            usuarioNormal.ShouldBeNull();

            // Ignorando filtros globales, debemos comprobar que sigue ahí pero con Eliminado = true
            var usuarioSoftDeleted = await dbContext.Usuarios
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.Id == usuario.Id);

            usuarioSoftDeleted.ShouldNotBeNull();
            usuarioSoftDeleted.Eliminado.ShouldBeTrue();
        });
    }

    [Test]
    public async Task EliminarUsuario_ConIdInexistente_DebeLanzarKeyNotFoundException()
    {
        // Arrange
        var idInexistente = Guid.NewGuid();
        var command = new EliminarUsuarioCommand(idInexistente);

        // Act & Assert
        var ex = await Should.ThrowAsync<KeyNotFoundException>(async () =>
        {
            await Sender.Send(command);
        });

        ex.Message.ShouldContain("no fue encontrado");
    }

    [Test]
    public async Task EliminarUsuario_SoftDeleted_DebePermitirRecrearMismoEmail()
    {
        // Arrange - Crear y luego eliminar un usuario
        var emailComun = "maria.softdelete@example.com";
        var usuarioOriginal = UsuarioTestDataFactory.GenerarUsuarioEntidad(email: emailComun);
        
        await ExecuteDbContextAsync(async dbContext =>
        {
            dbContext.Usuarios.Add(usuarioOriginal);
            await dbContext.SaveChangesAsync();
        });

        // Soft delete del usuario original
        var deleteCommand = new EliminarUsuarioCommand(usuarioOriginal.Id);
        await Sender.Send(deleteCommand);

        // Act - Intentar crear otro usuario con el mismo email
        var createCommand = UsuarioTestDataFactory.GenerarCrearUsuarioCommand(email: emailComun);
        var nuevoUsuarioId = await Sender.Send(createCommand);

        // Assert - Debe permitirse porque el índice único tiene filtro "Eliminado = 0"
        nuevoUsuarioId.ShouldNotBe(Guid.Empty);
        nuevoUsuarioId.ShouldNotBe(usuarioOriginal.Id);

        await ExecuteDbContextAsync(async dbContext =>
        {
            var totalUsuariosActivos = await dbContext.Usuarios
                .CountAsync(u => u.Email == Api.Domain.ValueObjects.Email.From(emailComun));
            
            var totalUsuariosBase = await dbContext.Usuarios
                .IgnoreQueryFilters()
                .CountAsync(u => u.Email == Api.Domain.ValueObjects.Email.From(emailComun));

            totalUsuariosActivos.ShouldBe(1);
            totalUsuariosBase.ShouldBe(2); // El eliminado y el nuevo activo
        });
    }

    [Test]
    public async Task EliminarUsuario_PorHttp_ConIdExistente_DebeRetornar204NoContent()
    {
        // Arrange
        var usuario = UsuarioTestDataFactory.GenerarUsuarioEntidad();
        await ExecuteDbContextAsync(async dbContext =>
        {
            dbContext.Usuarios.Add(usuario);
            await dbContext.SaveChangesAsync();
        });

        // Act
        var response = await Client.DeleteAsync($"/api/usuarios/{usuario.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        await ExecuteDbContextAsync(async dbContext =>
        {
            var existe = await dbContext.Usuarios.AnyAsync(u => u.Id == usuario.Id);
            existe.ShouldBeFalse();
        });
    }

    [Test]
    public async Task EliminarUsuario_PorHttp_ConIdInexistente_DebeRetornar404NotFound()
    {
        // Arrange
        var idInexistente = Guid.NewGuid();

        // Act
        var response = await Client.DeleteAsync($"/api/usuarios/{idInexistente}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
