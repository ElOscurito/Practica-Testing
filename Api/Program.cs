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
