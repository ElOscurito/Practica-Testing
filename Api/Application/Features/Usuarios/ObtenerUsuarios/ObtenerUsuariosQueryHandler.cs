using MediatR;
using Microsoft.EntityFrameworkCore;
using Api.Application.Abstractions;

namespace Api.Application.Features.Usuarios.ObtenerUsuarios;

public sealed class ObtenerUsuariosQueryHandler(IApplicationDbContext dbContext) 
    : IRequestHandler<ObtenerUsuariosQuery, IReadOnlyList<UsuarioDto>>
{
    public async Task<IReadOnlyList<UsuarioDto>> Handle(ObtenerUsuariosQuery request, CancellationToken cancellationToken)
    {
        var usuarios = await dbContext.Usuarios
            .AsNoTracking()
            .Select(u => new UsuarioDto(
                u.Id,
                u.Nombre,
                u.Apellido,
                u.Email.Value
            ))
            .ToListAsync(cancellationToken);

        return usuarios;
    }
}
