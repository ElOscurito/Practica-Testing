using MediatR;
using Microsoft.EntityFrameworkCore;
using Api.Infrastructure.Data;

namespace Api.Application.Features.Usuarios.ObtenerUsuarioPorId;

public record ObtenerUsuarioPorIdQuery(Guid Id) : IRequest<UsuarioDetalleDto?>;

public record UsuarioDetalleDto(Guid Id, string Nombre, string Apellido, string Email);

public sealed class ObtenerUsuarioPorIdQueryHandler(ApplicationDbContext dbContext)
    : IRequestHandler<ObtenerUsuarioPorIdQuery, UsuarioDetalleDto?>
{
    public async Task<UsuarioDetalleDto?> Handle(ObtenerUsuarioPorIdQuery request, CancellationToken cancellationToken)
    {
        var usuario = await dbContext.Usuarios
            .AsNoTracking()
            .Where(u => u.Id == request.Id)
            .Select(u => new UsuarioDetalleDto(
                u.Id,
                u.Nombre,
                u.Apellido,
                u.Email.Value
            ))
            .FirstOrDefaultAsync(cancellationToken);

        return usuario;
    }
}
