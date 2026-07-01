using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using Shouldly;
using Microsoft.EntityFrameworkCore;
using Api.Application.Features.Usuarios.ObtenerUsuarios;
using Api.Tests.Factories;

namespace Api.Tests.Features.Usuarios.Queries;

[TestFixture]
public class ObtenerUsuariosTests : IntegrationTestBase
{
    [Test]
    public async Task ObtenerUsuarios_PorHttp_DebeRetornarUsuariosRegistrados()
    {
        // Arrange - Sembrar datos fake mediante el factory en la base de datos de pruebas
        var usuario1 = UsuarioTestDataFactory.GenerarUsuarioEntidad();
        var usuario2 = UsuarioTestDataFactory.GenerarUsuarioEntidad();

        await ExecuteDbContextAsync(async dbContext =>
        {
            dbContext.Usuarios.AddRange(usuario1, usuario2);
            await dbContext.SaveChangesAsync();
        });

        // Act
        var response = await Client.GetAsync("/api/usuarios");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var usuarios = await response.Content.ReadFromJsonAsync<List<UsuarioDto>>();
        usuarios.ShouldNotBeNull();
        usuarios.Count.ShouldBeGreaterThanOrEqualTo(2);
        
        usuarios.Any(u => u.Nombre == usuario1.Nombre && u.Apellido == usuario1.Apellido && u.Id == usuario1.Id).ShouldBeTrue();
        usuarios.Any(u => u.Nombre == usuario2.Nombre && u.Apellido == usuario2.Apellido && u.Id == usuario2.Id).ShouldBeTrue();
    }

    [Test]
    public async Task ObtenerUsuarios_CuandoNoHayUsuarios_DebeRetornarListaVacia()
    {
        // Arrange - La base de datos es vaciada por Respawn al iniciar la prueba
        
        // Act
        var query = new ObtenerUsuariosQuery();
        var usuarios = await Sender.Send(query);

        // Assert
        usuarios.ShouldNotBeNull();
        usuarios.ShouldBeEmpty();
    }

    [Test]
    public async Task ObtenerUsuarios_PorHttp_CuandoNoHayUsuarios_DebeRetornarListaVacia()
    {
        // Arrange - La base de datos es vaciada por Respawn
        
        // Act
        var response = await Client.GetAsync("/api/usuarios");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var usuarios = await response.Content.ReadFromJsonAsync<List<UsuarioDto>>();
        usuarios.ShouldNotBeNull();
        usuarios.ShouldBeEmpty();
    }

    [Test]
    public async Task ObtenerUsuarios_DebeMapearCamposCorrectamente()
    {
        // Arrange
        var usuario = UsuarioTestDataFactory.GenerarUsuarioEntidad();
        await ExecuteDbContextAsync(async dbContext =>
        {
            dbContext.Usuarios.Add(usuario);
            await dbContext.SaveChangesAsync();
        });

        // Act
        var query = new ObtenerUsuariosQuery();
        var result = await Sender.Send(query);

        // Assert
        result.ShouldNotBeNull();
        result.Count.ShouldBe(1);
        
        var dto = result[0];
        dto.Id.ShouldBe(usuario.Id);
        dto.Nombre.ShouldBe(usuario.Nombre);
        dto.Apellido.ShouldBe(usuario.Apellido);
    }
}
