using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Api.Infrastructure.Data;
using Api.Domain.ValueObjects;

namespace Api.Application.Features.Usuarios.ActualizarUsuario;

public record ActualizarUsuarioCommand(Guid Id, string Nombre, string Apellido, string Email) : IRequest;

public sealed class ActualizarUsuarioValidator : AbstractValidator<ActualizarUsuarioCommand>
{
    public ActualizarUsuarioValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("El ID del usuario es requerido.");
        
        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre es requerido.")
            .MaximumLength(100).WithMessage("El nombre no puede superar los 100 caracteres.");

        RuleFor(x => x.Apellido)
            .NotEmpty().WithMessage("El apellido es requerido.")
            .MaximumLength(100).WithMessage("El apellido no puede superar los 100 caracteres.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("El email es requerido.")
            .EmailAddress().WithMessage("El email no tiene un formato válido.");
    }
}

public sealed class ActualizarUsuarioCommandHandler(ApplicationDbContext dbContext)
    : IRequestHandler<ActualizarUsuarioCommand>
{
    public async Task Handle(ActualizarUsuarioCommand request, CancellationToken cancellationToken)
    {
        var usuario = await dbContext.Usuarios
            .FirstOrDefaultAsync(u => u.Id == request.Id, cancellationToken);

        if (usuario is null)
        {
            throw new KeyNotFoundException($"El usuario con ID '{request.Id}' no fue encontrado.");
        }

        var nuevoEmail = Email.From(request.Email);

        var emailExiste = await dbContext.Usuarios
            .AnyAsync(u => u.Id != request.Id && u.Email == nuevoEmail, cancellationToken);

        if (emailExiste)
        {
            throw new InvalidOperationException($"El correo electrónico '{request.Email}' ya está registrado por otro usuario.");
        }

        usuario.ActualizarNombreYApellido(request.Nombre, request.Apellido);
        usuario.ActualizarEmail(nuevoEmail);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
