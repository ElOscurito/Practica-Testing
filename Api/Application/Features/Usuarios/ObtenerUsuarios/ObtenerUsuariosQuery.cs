using MediatR;

namespace Api.Application.Features.Usuarios.ObtenerUsuarios;

public record ObtenerUsuariosQuery : IRequest<IReadOnlyList<UsuarioDto>>;
