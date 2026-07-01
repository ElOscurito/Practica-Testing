using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Api.Infrastructure.Data;
using Api.Domain.Entities;
using Api.Domain.ValueObjects;

namespace Api.Application.Features.Usuarios.CrearUsuario;

public record CrearUsuarioCommand(string Nombre, string Apellido, string Email) : IRequest<Guid>;

public sealed class CrearUsuarioValidator : AbstractValidator<CrearUsuarioCommand>
{
    public CrearUsuarioValidator()
    {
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

public sealed class CrearUsuarioCommandHandler(ApplicationDbContext dbContext) 
    : IRequestHandler<CrearUsuarioCommand, Guid>
{
    public async Task<Guid> Handle(CrearUsuarioCommand request, CancellationToken cancellationToken)
    {
        var email = Email.From(request.Email);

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
