using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Replenishment.Application.Runs;
using Replenishment.Infrastructure.Persistence;
using Replenishment.Infrastructure.Persistence.Repositories;
using Replenishment.Infrastructure.Persistence.Seeding;

namespace Replenishment.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the database, the Identity user store and the repositories. Program.cs calls this once at startup.
    /// <paramref name="demoUsers"/> is null outside Development, so no demo accounts are created there.
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString,
        DemoUserSettings? demoUsers)
    {
        services.AddDbContext<AppDbContext>(options =>
            options
                .UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention()
                // Seed the brief's runs, the roles and (Development only) the demo users whenever migrations are applied.
                // EF Core calls these; both are needed: the dotnet-ef tool uses the synchronous one, the app the async one.
                .UseSeeding((context, _) => SeedData.Seed(context, demoUsers))
                .UseAsyncSeeding((context, _, cancellationToken) => SeedData.SeedAsync(context, demoUsers, cancellationToken)));

        // ASP.NET Identity: users and roles stored in AppDbContext, plus SignInManager for password sign-in.
        // Cookie settings and authorization rules are web concerns, so they are configured in the API's Program.cs.
        services
            .AddIdentityCore<IdentityUser>(options =>
            {
                // Lock an account for 5 minutes after 5 wrong passwords, to slow down password guessing.
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                options.User.RequireUniqueEmail = true;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager();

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
