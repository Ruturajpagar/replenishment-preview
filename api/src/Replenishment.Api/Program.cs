using Replenishment.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Development reads this from appsettings.Development.json; other environments set
// the ConnectionStrings__Replenishment environment variable. Fail at startup if it is missing.
var connectionString = builder.Configuration.GetConnectionString("Replenishment")
    ?? throw new InvalidOperationException("Connection string 'Replenishment' is not configured.");

builder.Services.AddInfrastructure(connectionString);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    // Local convenience: create/upgrade the database and load the sample runs on startup.
    // Other environments apply migrations explicitly with "dotnet ef database update" as a deployment step.
    await app.Services.MigrateDatabaseAsync();

    app.MapOpenApi();
}

app.MapControllers();

// Simple liveness check used to confirm the API is running.
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();
