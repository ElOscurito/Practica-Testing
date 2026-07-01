using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using Shouldly;
using Microsoft.EntityFrameworkCore;
using Api.Application.Features.Usuarios.ObtenerUsuarioPorId;
using Api.Tests.Factories;

namespace Api.Tests.Features.Usuarios.Queries;

[TestFixture]
public class ObtenerUsuarioPorIdTests : IntegrationTestBase
{
    [Test]
    public async Task ObtenerUsuarioPorId_ConIdExistente_DebeRetornarUsuarioDetalleDto()
    {
        // Arrange
        var usuario = UsuarioTestDataFactory.GenerarUsuarioEntidad();
        await ExecuteDbContextAsync(async dbContext =>
        {
            dbContext.Usuarios.Add(usuario);
            await dbContext.SaveChangesAsync();
        });

        var query = new ObtenerUsuarioPorIdQuery(usuario.Id);

        // Act
        var result = await Sender.Send(query);

        // Assert
        result.ShouldNotBeNull();
        result.Id.ShouldBe(usuario.Id);
        result.Nombre.ShouldBe(usuario.Nombre);
        result.Apellido.ShouldBe(usuario.Apellido);
        result.Email.ShouldBe(usuario.Email.Value);
    }

    [Test]
    public async Task ObtenerUsuarioPorId_ConIdInexistente_DebeRetornarNull()
    {
        // Arrange
        var idInexistente = Guid.NewGuid();
        var query = new ObtenerUsuarioPorIdQuery(idInexistente);

        // Act
        var result = await Sender.Send(query);

        // Assert
        result.ShouldBeNull();
    }

    [Test]
    public async Task ObtenerUsuarioPorId_PorHttp_ConIdExistente_DebeRetornar200OKYUsuarioDetalleDto()
    {
        // Arrange
        var usuario = UsuarioTestDataFactory.GenerarUsuarioEntidad();
        await ExecuteDbContextAsync(async dbContext =>
        {
            dbContext.Usuarios.Add(usuario);
            await dbContext.SaveChangesAsync();
        });

        // Act
        var response = await Client.GetAsync($"/api/usuarios/{usuario.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        
        var result = await response.Content.ReadFromJsonAsync<UsuarioDetalleDto>();
        result.ShouldNotBeNull();
        result.Id.ShouldBe(usuario.Id);
        result.Nombre.ShouldBe(usuario.Nombre);
        result.Apellido.ShouldBe(usuario.Apellido);
        result.Email.ShouldBe(usuario.Email.Value);
    }

    [Test]
    public async Task ObtenerUsuarioPorId_PorHttp_ConIdInexistente_DebeRetornar404NotFound()
    {
        // Arrange
        var idInexistente = Guid.NewGuid();

        // Act
        var response = await Client.GetAsync($"/api/usuarios/{idInexistente}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
