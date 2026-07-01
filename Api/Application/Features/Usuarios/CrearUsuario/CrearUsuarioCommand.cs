using MediatR;

namespace Api.Application.Features.Usuarios.CrearUsuario;

public record CrearUsuarioCommand(string Nombre, string Apellido, string Email) : IRequest<Guid>;
