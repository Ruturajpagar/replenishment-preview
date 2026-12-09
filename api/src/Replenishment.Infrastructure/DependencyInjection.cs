using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Replenishment.Application.Runs;
using Replenishment.Infrastructure.Persistence;
using Replenishment.Infrastructure.Persistence.Repositories;

namespace Replenishment.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers the database and the repositories. Program.cs calls this once at startup.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention());

        services.AddScoped<IAllocationRunRepository, AllocationRunRepository>();

        return services;
    }
}
