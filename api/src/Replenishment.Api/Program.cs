using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Replenishment.Application;
using Replenishment.Infrastructure;
using Replenishment.Infrastructure.Persistence.Seeding;

var builder = WebApplication.CreateBuilder(args);

// Development reads this from appsettings.Development.json; other environments set
// the ConnectionStrings__Replenishment environment variable. Fail at startup if it is missing.
var connectionString = builder.Configuration.GetConnectionString("Replenishment")
    ?? throw new InvalidOperationException("Connection string 'Replenishment' is not configured.");

// Only appsettings.Development.json has a DemoUsers section, so this is null everywhere else.
var demoUsers = builder.Configuration.GetSection("DemoUsers").Get<DemoUserSettings>();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString, demoUsers);

// Sign-in uses the ASP.NET Identity cookie.
builder.Services
    .AddAuthentication(IdentityConstants.ApplicationScheme)
    .AddIdentityCookies();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "replenishment.auth";
    options.Cookie.HttpOnly = true;                  // not readable from JavaScript
    options.Cookie.SameSite = SameSiteMode.Strict;   // not sent on requests started by other sites (CSRF protection)
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest           // local http
        : CookieSecurePolicy.Always;                 // https only everywhere else
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = true;                // each request within 30 minutes extends the session

    // This is an API: answer 401/403 instead of redirecting to a login page.
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

// Secure by default: every endpoint needs a signed-in user unless it is marked [AllowAnonymous].
// Admin-only endpoints add [Authorize(Roles = Roles.Admin)] on top of this.
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

// Enums travel as text ("PartiallyFilled"), not numbers, so the API is readable and the UI does not depend on enum order.
builder.Services
    .AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    // Local convenience: create/upgrade the database and load the sample runs and demo users on startup.
    // Other environments apply migrations explicitly with "dotnet ef database update" as a deployment step.
    await app.Services.MigrateDatabaseAsync();

    app.MapOpenApi().AllowAnonymous();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Simple liveness check used to confirm the API is running.
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();

app.Run();
