using Microsoft.EntityFrameworkCore;
using Replenishment.Api.Data;

var builder = WebApplication.CreateBuilder(args);

// Development reads this from appsettings.Development.json; other environments set
// the ConnectionStrings__Replenishment environment variable. Fail at startup if it is missing.
var connectionString = builder.Configuration.GetConnectionString("Replenishment")
    ?? throw new InvalidOperationException("Connection string 'Replenishment' is not configured.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention());

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();

// Simple liveness check used to confirm the API is running.
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();
