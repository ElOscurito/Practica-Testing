using Bogus;
using Microsoft.EntityFrameworkCore;
using Api.Domain.Entities;
using Api.Domain.ValueObjects;

namespace Api.Infrastructure.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(ApplicationDbContext context)
    {
        // Aseguramos que la base de datos esté creada y aplicada
        await context.Database.EnsureCreatedAsync();

        // Si ya hay usuarios, no sembramos datos
        if (await context.Usuarios.AnyAsync())
        {
            return;
        }

        // Generación de semillas usando Bogus (Localización en Español)
        var faker = new Faker("es");
        var usuarios = new List<Usuario>();

        // Usamos un HashSet para garantizar correos únicos
        var emailsGenerados = new HashSet<string>();

        for (int i = 0; i < 20; i++)
        {
            string emailString;
            do
            {
                emailString = faker.Internet.Email();
            } 
            while (emailsGenerados.Contains(emailString));

            emailsGenerados.Add(emailString);

            var usuario = new Usuario(
                Guid.NewGuid(),
                faker.Name.FirstName(),
                faker.Name.LastName(),
                Email.From(emailString)
            );

            usuarios.Add(usuario);
        }

        context.Usuarios.AddRange(usuarios);
        await context.SaveChangesAsync();
    }
}
