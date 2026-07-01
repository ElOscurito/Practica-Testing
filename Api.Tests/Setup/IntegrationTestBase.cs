extern alias TestsAppHost;

using NUnit.Framework;
using Aspire.Hosting;
using Aspire.Hosting.Testing;
using Microsoft.AspNetCore.Mvc.Testing;
using Respawn;
using Api.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using MediatR;
using Microsoft.Data.SqlClient;

namespace Api.Tests;

[SetUpFixture]
public class TestAssemblySetup
{
    private static DistributedApplication? _appHost;
    private static WebApplicationFactory<global::Program>? _factory;
    private static Respawner? _respawner;
    private static string? _connectionString;

    public static HttpClient CreateClient() => _factory?.CreateClient() ?? throw new InvalidOperationException("Factory no inicializada.");
    public static IServiceProvider Services => _factory?.Services ?? throw new InvalidOperationException("Factory no inicializada.");
    
    public static async Task ResetDatabaseAsync()
    {
        if (_respawner != null && _connectionString != null)
        {
            await _respawner.ResetAsync(_connectionString);
        }
    }

    [OneTimeSetUp]
    public async Task GlobalSetUp()
    {
        // 1. Iniciar el AppHost de pruebas para la base de datos (AspireApp)
        var appHostBuilder = await DistributedApplicationTestingBuilder.CreateAsync<TestsAppHost::Projects.Api_Tests_AppHost>();
        
        _appHost = await appHostBuilder.BuildAsync();
        await _appHost.StartAsync();

        // 2. Obtener la cadena de conexión de la BD
        var rawConnectionString = await _appHost.GetConnectionStringAsync("bd");

        if (string.IsNullOrEmpty(rawConnectionString))
        {
            throw new InvalidOperationException("No se pudo obtener la cadena de conexión de la base de datos de pruebas.");
        }

        // Asegurar que confiamos en el certificado del servidor para la base de datos en contenedor local
        _connectionString = rawConnectionString.Contains("TrustServerCertificate", StringComparison.OrdinalIgnoreCase)
            ? rawConnectionString
            : $"{rawConnectionString};TrustServerCertificate=True;";

        // Establecer variable de entorno para que el Web API lea la cadena de conexión de pruebas de Aspire
        Environment.SetEnvironmentVariable("ConnectionStrings__bd", _connectionString);

        // 3. Configurar e iniciar WebApplicationFactory (MVC Testing)
        _factory = new WebApplicationFactory<global::Program>();

        const int maxRetries = 10;

        // 4. Utilizar SqlConnection directamente para validar que SQL Server esté listo antes de usar EF Core
        for (var retry = 1; retry <= maxRetries; retry++)
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();
                break;
            }
            catch (Exception)
            {
                if (retry == maxRetries)
                {
                    throw;
                }
                await Task.Delay(2000);
            }
        }

        // 5. Asegurar que la base de datos esté creada (usar ApplicationDbContext)
        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await dbContext.Database.EnsureCreatedAsync();
        }

        // 6. Inicializar Respawn para la limpieza de BD con reintentos
        for (var retry = 1; retry <= maxRetries; retry++)
        {
            try
            {
                _respawner = await Respawner.CreateAsync(_connectionString, new RespawnerOptions
                {
                    TablesToIgnore = ["__EFMigrationsHistory"]
                });
                break;
            }
            catch (Exception)
            {
                if (retry == maxRetries)
                {
                    throw;
                }
                await Task.Delay(2000);
            }
        }
    }

    [OneTimeTearDown]
    public async Task GlobalTearDown()
    {
        Environment.SetEnvironmentVariable("ConnectionStrings__bd", null);

        if (_factory != null)
        {
            await _factory.DisposeAsync();
        }

        if (_appHost != null)
        {
            await _appHost.DisposeAsync();
        }
    }
}

public abstract class IntegrationTestBase
{
    private IServiceScope? _testScope;

    protected HttpClient Client { get; private set; } = null!;
    protected ISender Sender { get; private set; } = null!;
    protected IServiceProvider Services => TestAssemblySetup.Services;

    [SetUp]
    public async Task SetUp()
    {
        Client = TestAssemblySetup.CreateClient();
        
        // Crear un scope por cada prueba para poder resolver correctamente servicios scoped como MediatR y FluentValidation
        _testScope = Services.CreateScope();
        Sender = _testScope.ServiceProvider.GetRequiredService<ISender>();
        
        // Reiniciar base de datos para garantizar aislamiento entre tests
        await TestAssemblySetup.ResetDatabaseAsync();
    }

    [TearDown]
    public void TearDown()
    {
        _testScope?.Dispose();
        Client?.Dispose();
    }

    protected async Task ExecuteDbContextAsync(Func<ApplicationDbContext, Task> action)
    {
        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await action(context);
    }

    protected async Task<T> ExecuteDbContextAsync<T>(Func<ApplicationDbContext, Task<T>> action)
    {
        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await action(context);
    }
}
