using MediatR;
using Microsoft.EntityFrameworkCore;
using Api.Infrastructure.Data;

namespace Api.Application.Features.Usuarios.ObtenerUsuarios;

public record ObtenerUsuariosQuery : IRequest<IReadOnlyList<UsuarioDto>>;

public record UsuarioDto(Guid Id, string Nombre, string Apellido);

public sealed class ObtenerUsuariosQueryHandler(ApplicationDbContext dbContext)
    : IRequestHandler<ObtenerUsuariosQuery, IReadOnlyList<UsuarioDto>>
{
    public async Task<IReadOnlyList<UsuarioDto>> Handle(ObtenerUsuariosQuery request, CancellationToken cancellationToken)
    {
        var usuarios = await dbContext.Usuarios
            .AsNoTracking()
            .Select(u => new UsuarioDto(
                u.Id,
                u.Nombre,
                u.Apellido
            ))
            .ToListAsync(cancellationToken);

        return usuarios;
    }
}
