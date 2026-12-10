using Microsoft.Extensions.DependencyInjection;
using Replenishment.Application.Preview;
using Replenishment.Application.Runs;

namespace Replenishment.Application;

public static class DependencyInjection
{
    /// <summary>Registers the application services (use cases). Program.cs calls this once at startup.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IRunService, RunService>();
        services.AddScoped<IPreviewService, PreviewService>();

        return services;
    }
}
