using MediatR;
using Microsoft.EntityFrameworkCore;
using Api.Application.Abstractions;
using Api.Domain.Entities;
using Api.Domain.ValueObjects;

namespace Api.Application.Features.Usuarios.CrearUsuario;

public sealed class CrearUsuarioCommandHandler(IApplicationDbContext dbContext) 
    : IRequestHandler<CrearUsuarioCommand, Guid>
{
    public async Task<Guid> Handle(CrearUsuarioCommand request, CancellationToken cancellationToken)
    {
        var email = Email.From(request.Email);

        // Validar si el email ya existe en persistencia
        var emailExiste = await dbContext.Usuarios
            .AnyAsync(u => u.Email == email, cancellationToken);

        if (emailExiste)
        {
            throw new InvalidOperationException($"El correo electrónico '{request.Email}' ya está registrado.");
        }

        var usuario = new Usuario(
            Guid.NewGuid(),
            request.Nombre,
            request.Apellido,
            email
        );

        dbContext.Usuarios.Add(usuario);
        await dbContext.SaveChangesAsync(cancellationToken);

        return usuario.Id;
    }
}
