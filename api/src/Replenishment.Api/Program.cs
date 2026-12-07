var builder = WebApplication.CreateBuilder(args);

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
