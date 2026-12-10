using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Replenishment.Infrastructure;
using Replenishment.Infrastructure.Persistence;

namespace Replenishment.Api.Tests.Infrastructure;

/// <summary>
/// Runs the real API in memory (same Program.cs, controllers, auth and middleware) against a separate
/// PostgreSQL database, so the development data is never touched. The database is dropped and rebuilt
/// from the migrations once per test run, then seeded with the brief's runs and two test users.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // Same Docker container as development, different database. CI or another machine can override it
    // with the REPLENISHMENT_TEST_CONNECTION environment variable.
    private const string DefaultConnectionString =
        "Host=localhost;Port=5434;Database=replenishment_test;Username=replenishment;Password=replenishment_dev";

    public const string AdminEmail = "admin@test.local";
    public const string AdminPassword = "AdminTest123!";
    public const string ViewerEmail = "viewer@test.local";
    public const string ViewerPassword = "ViewerTest123!";

    private readonly string _connectionString;

    public ApiFactory()
    {
        _connectionString = Environment.GetEnvironmentVariable("REPLENISHMENT_TEST_CONNECTION") ?? DefaultConnectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // "Testing" is not Development: no automatic migration, no OpenAPI, and the cookie is HTTPS-only,
        // so the tests run with the production security settings.
        builder.UseEnvironment("Testing");

        // UseSetting values are visible to Program.cs before it reads its configuration.
        builder.UseSetting("ConnectionStrings:Replenishment", _connectionString);
        builder.UseSetting("DemoUsers:AdminEmail", AdminEmail);
        builder.UseSetting("DemoUsers:AdminPassword", AdminPassword);
        builder.UseSetting("DemoUsers:ViewerEmail", ViewerEmail);
        builder.UseSetting("DemoUsers:ViewerPassword", ViewerPassword);
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
    }

    public async Task InitializeAsync()
    {
        using (var scope = Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await dbContext.Database.EnsureDeletedAsync();
        }

        // Same path as a real deployment: apply the migrations, then the seeding runs.
        await Services.MigrateDatabaseAsync();
    }

    Task IAsyncLifetime.DisposeAsync()
    {
        return DisposeAsync().AsTask();
    }

    /// <summary>A client that keeps cookies between requests, like a browser. HTTPS because the cookie is Secure.</summary>
    public HttpClient CreateBrowserClient()
    {
        return CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = true,
        });
    }

    /// <summary>A client already signed in as the given user.</summary>
    public async Task<HttpClient> CreateSignedInClientAsync(string email, string password)
    {
        var client = CreateBrowserClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        response.EnsureSuccessStatusCode();
        return client;
    }

    public Task<HttpClient> CreateAdminClientAsync() => CreateSignedInClientAsync(AdminEmail, AdminPassword);

    public Task<HttpClient> CreateViewerClientAsync() => CreateSignedInClientAsync(ViewerEmail, ViewerPassword);
}

/// <summary>All API test classes share one ApiFactory (one server, one database) and run one after another.</summary>
[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "API";
}
