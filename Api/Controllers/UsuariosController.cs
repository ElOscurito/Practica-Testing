using Microsoft.AspNetCore.Mvc;
using MediatR;
using Api.Application.Features.Usuarios.CrearUsuario;
using Api.Application.Features.Usuarios.ObtenerUsuarios;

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
            return CreatedAtAction(nameof(ObtenerTodos), new { }, id);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IReadOnlyList<UsuarioDto>))]
    public async Task<IActionResult> ObtenerTodos(CancellationToken cancellationToken)
    {
        var query = new ObtenerUsuariosQuery();
        var usuarios = await sender.Send(query, cancellationToken);
        return Ok(usuarios);
    }
}
