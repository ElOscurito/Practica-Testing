using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Api.Infrastructure.Data;

namespace Api.Application.Features.Usuarios.EliminarUsuario;

public record EliminarUsuarioCommand(Guid Id) : IRequest;

public sealed class EliminarUsuarioValidator : AbstractValidator<EliminarUsuarioCommand>
{
    public EliminarUsuarioValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("El ID del usuario es requerido.");
    }
}

public sealed class EliminarUsuarioCommandHandler(ApplicationDbContext dbContext)
    : IRequestHandler<EliminarUsuarioCommand>
{
    public async Task Handle(EliminarUsuarioCommand request, CancellationToken cancellationToken)
    {
        var usuario = await dbContext.Usuarios
            .FirstOrDefaultAsync(u => u.Id == request.Id, cancellationToken);

        if (usuario is null)
        {
            throw new KeyNotFoundException($"El usuario con ID '{request.Id}' no fue encontrado.");
        }

        usuario.Eliminar();

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
