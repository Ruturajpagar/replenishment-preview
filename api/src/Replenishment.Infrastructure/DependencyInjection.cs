using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Replenishment.Application.Runs;
using Replenishment.Infrastructure.Persistence;
using Replenishment.Infrastructure.Persistence.Repositories;
using Replenishment.Infrastructure.Persistence.Seeding;

namespace Replenishment.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers the database and the repositories. Program.cs calls this once at startup.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(options =>
            options
                .UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention()
                // Seed the brief's runs whenever migrations are applied. EF Core calls these; both are needed:
                // the dotnet-ef tool uses the synchronous one, the app uses the async one.
                .UseSeeding((context, _) => SeedData.Seed(context))
                .UseAsyncSeeding((context, _, cancellationToken) => SeedData.SeedAsync(context, cancellationToken)));

        services.AddScoped<IAllocationRunRepository, AllocationRunRepository>();

        return services;
    }

    /// <summary>Applies pending migrations, then EF Core runs the seeding above. Used at startup in Development.</summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider serviceProvider)
    {
        // The DbContext is scoped, so create a scope to get one outside of a web request.
        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await dbContext.Database.MigrateAsync();
    }
}
