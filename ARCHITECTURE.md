# Arquitectura Limpia en un Solo Proyecto con CQRS y Vertical Slices

Esta guía define las instrucciones de diseño, la estructura de carpetas y las convenciones de codificación para el proyecto API. El desarrollo sigue los principios de **Clean Architecture** (Arquitectura Limpia) adaptados a un enfoque de **un solo proyecto** (.NET Web API) y organizados mediante **CQRS y Vertical Slices (Rebanadas Verticales)** en la capa de aplicación.

---

## 1. Estructura General del Proyecto

En lugar de utilizar múltiples proyectos de biblioteca de clases (.csproj), todas las capas residen dentro del proyecto `Api` principal, estructuradas mediante carpetas principales. Esto simplifica las dependencias, reduce la fricción de compilación y acelera el desarrollo, manteniendo el desacoplamiento lógico.

La estructura de carpetas recomendada dentro del proyecto `Api` es la siguiente:

```text
Api/
│
├── Domain/                         # Capa de Dominio (Cero dependencias externas)
│   ├── Common/                     # Entidades base, Value Objects base
│   ├── Entities/                   # Entidades de negocio
│   ├── ValueObjects/               # Objetos de Valor (inmutables)
│   ├── Exceptions/                 # Excepciones específicas del dominio
│   └── Events/                     # Eventos de dominio
│
├── Application/                    # Capa de Aplicación (Lógica de Negocio y CQRS)
│   ├── Abstractions/               # Interfaces (Servicios externos, etc.)
│   ├── Behaviors/                  # Pipelines de MediatR (Validación, Logging, Transacciones)
│   └── Features/                   # Vertical Slices (Archivos únicos por caso de uso)
│       └── Usuarios/               # Módulo de Usuarios
│           ├── CrearUsuario.cs     # Archivo único: Command, Validator, Handler
│           ├── ActualizarUsuario.cs # Archivo único: Command, Validator, Handler
│           ├── EliminarUsuario.cs  # Archivo único: Command, Validator, Handler
│           ├── ObtenerUsuarioPorId.cs # Archivo único: Query, Handler, DTO
│           └── ObtenerUsuarios.cs  # Archivo único: Query, Handler, DTO
│
├── Infrastructure/                 # Capa de Infraestructura (Implementaciones Externas)
│   ├── Data/                       # Persistencia de Datos (EF Core, Dapper)
│   │   ├── ApplicationDbContext.cs
│   │   ├── Configurations/         # Mapeos de EF Core (IEntityTypeConfiguration)
│   │   └── Migrations/             # Migraciones de la Base de Datos
│   ├── Services/                   # Servicios externos (Email, Almacenamiento, Reloj)
│   └── Authentication/             # Seguridad, JWT, etc.
│
├── Controllers/ o Endpoints/       # Capa de Presentación (Rutas API, Controladores)
│   └── UsersController.cs          # Controladores que despachan comandos/consultas a MediatR
│
├── Program.cs                      # Configuración de dependencias y pipeline HTTP
└── Api.csproj
```

---

## 2. Capa de Dominio (`Domain/`)

Es el núcleo de la aplicación. **No debe tener dependencias** de ninguna librería externa (salvo excepciones muy justificadas) ni de otras carpetas de la aplicación. Contiene las reglas de negocio puras.

### Reglas Clave:
- **Entidades (`Entities/`)**: Objetos con una identidad única y un ciclo de vida. Sus estados se modifican a través de métodos de negocio, evitando propiedades de tipo set público (usar `private set` o encapsulación).
- **Objetos de Valor (`ValueObjects/`)**: Objetos sin identidad propia, definidos únicamente por sus propiedades. Son inmutables.
- **Eventos de Dominio (`Events/`)**: Hechos que han ocurrido en el dominio y que son de interés para otras partes del sistema.

### Ejemplo de Estructura de Dominio:

#### Objeto de Valor Base (`Domain/Common/ValueObject.cs`):
```csharp
namespace Api.Domain.Common;

public abstract class ValueObject : IEquatable<ValueObject>
{
    public abstract IEnumerable<object> GetEqualityComponents();

    public override bool Equals(object? obj)
    {
        if (obj is null || obj.GetType() != GetType()) return false;
        return GetEqualityComponents().SequenceEqual(((ValueObject)obj).GetEqualityComponents());
    }

    public override int GetHashCode()
    {
        return GetEqualityComponents()
            .Select(x => x?.GetHashCode() ?? 0)
            .Aggregate((x, y) => x ^ y);
    }

    public bool Equals(ValueObject? other) => Equals(obj: other);

    public static bool operator ==(ValueObject? left, ValueObject? right) => Equals(left, right);
    public static bool operator !=(ValueObject? left, ValueObject? right) => !Equals(left, right);
}
```

#### Entidad Base (`Domain/Common/Entity.cs`):
```csharp
namespace Api.Domain.Common;

public abstract class Entity<TId>
{
    public TId Id { get; protected set; } = default!;
    
    private readonly List<IDomainEvent> _domainEvents = [];
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public void AddDomainEvent(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);
    public void ClearDomainEvents() => _domainEvents.Clear();
}

public interface IDomainEvent { }
```

#### Objeto de Valor de Dominio (`Domain/ValueObjects/Email.cs`):
```csharp
using System.Text.RegularExpressions;
using Vogen;

namespace Api.Domain.ValueObjects;

[ValueObject<string>]
public partial class Email
{
    private static readonly Regex EmailRegex = new(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static Validation Validate(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Validation.Invalid("El email no puede estar vacío.");

        if (!EmailRegex.IsMatch(value))
            return Validation.Invalid("El formato del email es inválido.");

        return Validation.Ok;
    }

    private static string NormalizeInput(string value) => value.Trim().ToLowerInvariant();
}
```

#### Entidad de Dominio (`Domain/Entities/Usuario.cs`):
```csharp
using Api.Domain.Common;
using Api.Domain.ValueObjects;

namespace Api.Domain.Entities;

public sealed class Usuario : Entity<Guid>
{
    private Usuario() { }

    public Usuario(Guid id, string nombre, string apellido, Email email)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ArgumentException("El nombre no puede estar vacío.", nameof(nombre));

        if (string.IsNullOrWhiteSpace(apellido))
            throw new ArgumentException("El apellido no puede estar vacío.", nameof(apellido));

        ArgumentNullException.ThrowIfNull(email);

        Id = id;
        Nombre = nombre;
        Apellido = apellido;
        Email = email;
    }

    public string Nombre { get; private set; } = null!;
    public string Apellido { get; private set; } = null!;
    public Email Email { get; private set; } = null!;

    public void ActualizarNombreYApellido(string nuevoNombre, string nuevoApellido)
    {
        if (string.IsNullOrWhiteSpace(nuevoNombre))
            throw new ArgumentException("El nombre no puede estar vacío.", nameof(nuevoNombre));

        if (string.IsNullOrWhiteSpace(nuevoApellido))
            throw new ArgumentException("El apellido no puede estar vacío.", nameof(nuevoApellido));

        Nombre = nuevoNombre;
        Apellido = nuevoApellido;
    }

    public void ActualizarEmail(Email nuevoEmail)
    {
        ArgumentNullException.ThrowIfNull(nuevoEmail);
        Email = nuevoEmail;
    }
}
```

---

## 3. Capa de Aplicación (`Application/`)

Contiene los casos de uso del sistema. Se estructura utilizando **CQRS (Command Query Responsibility Segregation)** estructurado en **Vertical Slices**. 

### ¿Qué es una Rebanada Vertical (Vertical Slice)?
Cada funcionalidad de negocio (por ejemplo, "Crear Usuario", "Actualizar Perfil", "Obtener Detalles de Usuario") se trata como una rebanada vertical independiente que encapsula todo lo necesario para responder a esa petición. En lugar de separar comandos por carpetas generales de comandos y controladores, **todo lo relacionado a un caso de uso vive dentro de la misma carpeta de la característica**.

### Reglas Clave:
- Usamos **MediatR** para despachar los comandos y las consultas.
- Usamos **FluentValidation** para la validación de los datos entrantes (Comandos).
- Los casos de uso (handlers) consumen directamente `ApplicationDbContext` para simplificar y acelerar el acceso a datos.

### Ejemplo de Vertical Slice en un Solo Archivo (`Application/Features/Usuarios/CrearUsuario.cs`):

```csharp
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
        RuleFor(x => x.Nombre).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Apellido).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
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
            email);
        
        dbContext.Usuarios.Add(usuario);
        await dbContext.SaveChangesAsync(cancellationToken);

        return usuario.Id;
    }
}
```

---

## 4. Capa de Infraestructura (`Infrastructure/`)

Implementa todos los detalles técnicos que comunican a la aplicación con el exterior: bases de datos, APIs de terceros, criptografía, persistencia de datos.

### Reglas Clave:
- **Data (`Infrastructure/Data/`)**: Contiene el `DbContext` de Entity Framework Core, las migraciones y las configuraciones de entidades (`IEntityTypeConfiguration`).
- **Mapeos Relacionales**: Todo el mapeo de base de datos se realiza de forma explícita mediante clases de configuración para evitar ensuciar el Dominio con atributos de persistencia.

### Ejemplo de Infraestructura:

#### Contexto de EF Core (`Infrastructure/Data/ApplicationDbContext.cs`):
```csharp
using Microsoft.EntityFrameworkCore;
using Api.Domain.Entities;

namespace Api.Infrastructure.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) 
    : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Aplica todas las configuraciones de IEntityTypeConfiguration en este assembly
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
```

#### Configuración de Entidad (`Infrastructure/Data/Configurations/UsuarioConfiguration.cs`):
```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Api.Domain.Entities;
using Api.Domain.ValueObjects;

namespace Api.Infrastructure.Data.Configurations;

public class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("Usuarios");

        builder.HasKey(u => u.Id);

        builder.Property(u => u.Nombre)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(u => u.Apellido)
            .IsRequired()
            .HasMaxLength(100);

        // Mapeo del Objeto de Valor Email
        builder.Property(u => u.Email)
            .HasConversion(
                email => email.Value,
                value => Email.From(value))
            .IsRequired()
            .HasMaxLength(150);
            
        builder.HasIndex(u => u.Email).IsUnique();
    }
}
```

#### Siembra de Base de Datos con Bogus (`Infrastructure/Data/DbInitializer.cs`):
```csharp
using Bogus;
using Microsoft.EntityFrameworkCore;
using Api.Domain.Entities;
using Api.Domain.ValueObjects;

namespace Api.Infrastructure.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(ApplicationDbContext context)
    {
        await context.Database.EnsureCreatedAsync();

        if (await context.Usuarios.AnyAsync())
        {
            return;
        }

        var faker = new Faker("es");
        var usuarios = new List<Usuario>();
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
```

---

## 5. Capa de Presentación (Controladores / API Endpoints)

Es el punto de entrada de la aplicación HTTP. Recibe las solicitudes web, delega el trabajo al mediador de la Capa de Aplicación, y devuelve el código de estado HTTP adecuado.

### Reglas Clave:
- No se realiza lógica de negocio ni de validación compleja aquí.
- Los controladores o mapeadores de Endpoints inyectan `ISender` (de MediatR) y despachan los comandos.

#### Ejemplo de Controlador (`Controllers/UsuariosController.cs`):
```csharp
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Api.Application.Features.Usuarios.CrearUsuario;

namespace Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsuariosController(ISender sender) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Crear(CrearUsuarioCommand command, CancellationToken cancellationToken)
    {
        var usuarioId = await sender.Send(command, cancellationToken);
        return CreatedAtAction(nameof(ObtenerPorId), new { id = usuarioId }, usuarioId);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> ObtenerPorId(Guid id, CancellationToken cancellationToken)
    {
        // Despacharía a un ObtenerUsuarioPorIdQuery
        return Ok();
    }
}
```

---

## 6. Registro de Servicios (`Program.cs`)

Para mantener el `Program.cs` limpio y modular, se recomienda crear métodos de extensión para registrar cada capa de la arquitectura.

### Ejemplo Real:

```csharp
using FluentValidation;
using Api.Application.Abstractions;
using Api.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

// 1. Registro de base de datos con la integración de Aspire SQL Server Client
builder.AddSqlServerDbContext<ApplicationDbContext>("bd");

// Registrar la interfaz para desacoplamiento arquitectónico
builder.Services.AddScoped<IApplicationDbContext>(provider => 
    provider.GetRequiredService<ApplicationDbContext>());

// 2. Registro de MediatR
builder.Services.AddMediatR(cfg => 
{
    cfg.RegisterServicesFromAssembly(typeof(Program).Assembly);
});

// 3. Registro de FluentValidation
builder.Services.AddValidatorsFromAssembly(typeof(Program).Assembly);

// 4. Registro de Controladores y OpenAPI
builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

// 5. Inicialización y Siembra de Semillas en la Base de Datos (Development Mode)
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    try
    {
        await DbInitializer.SeedAsync(dbContext);
    }
    catch (Exception ex)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Ocurrió un error al sembrar la base de datos.");
    }
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
```

---

## 7. Directrices de Implementación Incremental

Al crear nuevas funciones (Vertical Slices):
1. **Dominio**: Define primero tus entidades y objetos de valor en `Domain/`.
2. **Infraestructura (Datos)**: Crea la configuración de base de datos (`IEntityTypeConfiguration`) y aplica una nueva migración de EF Core si es necesario.
3. **Aplicación (CQRS)**: Crea una carpeta dentro de `Application/Features/{NombreModulo}/{Operacion}/` y añade el Command/Query, Handler y Validator.
4. **Controlador/Endpoint**: Expón el endpoint de la API llamando a `ISender.Send` con el comando/consulta correspondiente.

---

## 8. Estrategia de Pruebas de Integración (Testing de Features)

Para garantizar la calidad de la aplicación y el correcto funcionamiento de las rebanadas verticales (Vertical Slices) interactuando con la base de datos real, se implementa una infraestructura de pruebas de integración robusta basada en **.NET Aspire, NUnit, Microsoft.AspNetCore.Mvc.Testing (MVC Testing)** y **Respawn**.

### Arquitectura de Pruebas

```mermaid
graph TD
    subgraph Api.Tests
        NUnit[NUnit Test Runner] --> AssemblySetup[TestAssemblySetup]
        AssemblySetup --> Factory[WebApplicationFactory]
        AssemblySetup --> Respawn[Respawner]
    end
    subgraph Api.Tests.AppHost
        AppHost[Aspire Distributed Application] --> SQL[SqlServer Container]
    end
    Factory -->|Usa Connection String| SQL
    Respawn -->|Limpia Tablas| SQL
```

### Componentes Clave de Testing

1. **Unificación de Configuración (`Setup/IntegrationTestBase.cs`)**:
   - Todo el código de infraestructura, orquestación y ciclo de vida de los tests se encuentra unificado en un solo archivo físico [IntegrationTestBase.cs](file:///C:/Users/Jesus/Desktop/Testing/Api.Tests/Setup/IntegrationTestBase.cs) en la carpeta `Setup/`, aislando completamente la plomería técnica de los tests reales.
   - **`TestAssemblySetup`**:
     - Decorado con `[SetUpFixture]`, inicializa los recursos del AppHost de pruebas (`extern alias TestsAppHost`) usando `DistributedApplicationTestingBuilder`, configurando la variable de entorno `ConnectionStrings__bd` y aplicando políticas de reintentos para SQL Server y Respawn.
   - **`IntegrationTestBase`**:
     - Clase abstracta de la cual heredan todos los tests. Ejecuta el reinicio rápido de tablas vía Respawn y gestiona un `IServiceScope` por cada prueba para resolver el pipeline de MediatR (`ISender`) de forma limpia.

2. **Factories de Datos Fake (`Factories/`)**:
   - Para evitar datos hardcodeados y acoplamientos, la generación de objetos de prueba y comandos se aísla en la clase `UsuarioTestDataFactory.cs` dentro de `Api.Tests/Factories/` haciendo uso de **Bogus** con localización en español.

3. **Aserciones Semánticas (`Shouldly`)**:
   - Se utiliza **Shouldly** para aserciones legibles y fluidas que proveen mensajes de error sumamente descriptivos en caso de fallo (e.g., `.ShouldBe()`, `.ShouldNotBe()`, `.Should.ThrowAsync()`).

### Separación de Tests de Comandos y Consultas (Queries) y Edge Cases

Para mantener la claridad y seguir los principios de CQRS, las pruebas de integración se dividen según su naturaleza en subcarpetas `Commands/` y `Queries/` dentro de cada Feature (por ejemplo, `Api.Tests/Features/Usuarios/Commands/` y `Api.Tests/Features/Usuarios/Queries/`).

Además, se deben diseñar pruebas para casos extremos (edge cases), tales como duplicidad de correos (incluyendo diferencias de mayúsculas/minúsculas y espacios en blanco), formatos incorrectos, longitudes máximas y comportamiento en base de datos vacía.

#### Ejemplo de Test de Comando (`Api.Tests/Features/Usuarios/Commands/CrearUsuarioTests.cs`):

```csharp
[TestFixture]
public class CrearUsuarioTests : IntegrationTestBase
{
    [Test]
    public async Task CrearUsuario_ConDatosValidos_DebeGuardarEnBaseDeDatos()
    {
        // Arrange
        var command = UsuarioTestDataFactory.GenerarCrearUsuarioCommand();

        // Act
        var usuarioId = await Sender.Send(command);

        // Assert
        usuarioId.ShouldNotBe(Guid.Empty);
        await ExecuteDbContextAsync(async dbContext =>
        {
            var usuario = await dbContext.Usuarios.FirstOrDefaultAsync(u => u.Id == usuarioId);
            usuario.ShouldNotBeNull();
            usuario.Nombre.ShouldBe(command.Nombre);
        });
    }

    [Test]
    public async Task CrearUsuario_ConEmailDuplicadoPorEspaciosYMayusculas_DebeDetectarloYLanzarException()
    {
        // Arrange (Edge Case)
        var command1 = UsuarioTestDataFactory.GenerarCrearUsuarioCommand(email: "juan.perez@example.com");
        var command2 = UsuarioTestDataFactory.GenerarCrearUsuarioCommand(email: "  JUAN.PEREZ@Example.com   ");

        await Sender.Send(command1);

        // Act & Assert
        var ex = await Should.ThrowAsync<InvalidOperationException>(async () =>
        {
            await Sender.Send(command2);
        });

        ex.Message.ShouldContain("ya está registrado");
    }
}
```

#### Ejemplo de Test de Consulta / Query (`Api.Tests/Features/Usuarios/Queries/ObtenerUsuariosTests.cs`):

```csharp
[TestFixture]
public class ObtenerUsuariosTests : IntegrationTestBase
{
    [Test]
    public async Task ObtenerUsuarios_CuandoNoHayUsuarios_DebeRetornarListaVacia()
    {
        // Arrange - La base de datos es vaciada por Respawn al iniciar la prueba
        
        // Act
        var query = new ObtenerUsuariosQuery();
        var usuarios = await Sender.Send(query);

        // Assert
        usuarios.ShouldNotBeNull();
        usuarios.ShouldBeEmpty();
    }
}
```
