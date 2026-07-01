using Microsoft.AspNetCore.Mvc;
using MediatR;
using Api.Application.Features.Usuarios.CrearUsuario;
using Api.Application.Features.Usuarios.ObtenerUsuarios;
using Api.Application.Features.Usuarios.ObtenerUsuarioPorId;
using Api.Application.Features.Usuarios.ActualizarUsuario;
using Api.Application.Features.Usuarios.EliminarUsuario;

namespace Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsuariosController(ISender sender) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(Guid))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
    public async Task<IActionResult> Crear([FromBody] CrearUsuarioCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var id = await sender.Send(command, cancellationToken);
            return CreatedAtAction(nameof(ObtenerPorId), new { id }, id);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (FluentValidation.ValidationException ex)
        {
            var errores = ex.Errors.Select(e => e.ErrorMessage);
            return BadRequest(errores);
        }
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(UsuarioDetalleDto))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerPorId(Guid id, CancellationToken cancellationToken)
    {
        var query = new ObtenerUsuarioPorIdQuery(id);
        var usuario = await sender.Send(query, cancellationToken);
        
        if (usuario is null)
        {
            return NotFound();
        }
        
        return Ok(usuario);
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IReadOnlyList<UsuarioDto>))]
    public async Task<IActionResult> ObtenerTodos(CancellationToken cancellationToken)
    {
        var query = new ObtenerUsuariosQuery();
        var usuarios = await sender.Send(query, cancellationToken);
        return Ok(usuarios);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(string))]
    public async Task<IActionResult> Actualizar(Guid id, [FromBody] ActualizarUsuarioCommand command, CancellationToken cancellationToken)
    {
        if (id != command.Id)
        {
            return BadRequest("El ID de la ruta no coincide con el ID del cuerpo.");
        }

        try
        {
            await sender.Send(command, cancellationToken);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (FluentValidation.ValidationException ex)
        {
            var errores = ex.Errors.Select(e => e.ErrorMessage);
            return BadRequest(errores);
        }
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(string))]
    public async Task<IActionResult> Eliminar(Guid id, CancellationToken cancellationToken)
    {
        var command = new EliminarUsuarioCommand(id);
        try
        {
            await sender.Send(command, cancellationToken);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
    }
}
