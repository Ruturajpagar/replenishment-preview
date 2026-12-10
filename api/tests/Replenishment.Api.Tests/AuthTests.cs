using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Replenishment.Api.Tests.Infrastructure;

namespace Replenishment.Api.Tests;

[Collection(ApiCollection.Name)]
public class AuthTests
{
    private readonly ApiFactory _factory;

    public AuthTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Login_returns_the_user_and_sets_a_secure_httponly_cookie()
    {
        var client = _factory.CreateBrowserClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new { email = ApiFactory.AdminEmail, password = ApiFactory.AdminPassword });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"), value => value.StartsWith("replenishment.auth="));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);

        var user = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(ApiFactory.AdminEmail, user.GetProperty("email").GetString());
        Assert.Equal(["Admin"], user.GetProperty("roles").EnumerateArray().Select(role => role.GetString()));
    }

    [Fact]
    public async Task Me_returns_the_signed_in_user()
    {
        var client = await _factory.CreateViewerClientAsync();

        var user = await client.GetFromJsonAsync<JsonElement>("/api/auth/me");

        Assert.Equal(ApiFactory.ViewerEmail, user.GetProperty("email").GetString());
        Assert.Equal(["Viewer"], user.GetProperty("roles").EnumerateArray().Select(role => role.GetString()));
    }

    [Fact]
    public async Task Wrong_password_and_unknown_email_get_the_same_401()
    {
        var client = _factory.CreateBrowserClient();

        var wrongPassword = await client.PostAsJsonAsync("/api/auth/login", new { email = ApiFactory.AdminEmail, password = "wrong-password" });
        var unknownEmail = await client.PostAsJsonAsync("/api/auth/login", new { email = "nobody@test.local", password = "wrong-password" });

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);

        // The same message for both, so the response does not reveal which emails have accounts.
        var first = await wrongPassword.Content.ReadFromJsonAsync<JsonElement>();
        var second = await unknownEmail.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(first.GetProperty("title").GetString(), second.GetProperty("title").GetString());
    }

    [Fact]
    public async Task Me_without_signing_in_returns_401()
    {
        var client = _factory.CreateBrowserClient();

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_ends_the_session()
    {
        var client = await _factory.CreateAdminClientAsync();

        var logout = await client.PostAsync("/api/auth/logout", null);
        var me = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Fact]
    public async Task Account_is_locked_after_five_wrong_passwords()
    {
        // A separate account, so locking it does not affect the other tests.
        const string email = "lockout@test.local";
        const string password = "LockoutTest123!";
        await CreateUserAsync(email, password);

        var client = _factory.CreateBrowserClient();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await client.PostAsJsonAsync("/api/auth/login", new { email, password = "wrong-password" });
        }

        // Now even the correct password is refused until the lockout ends.
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("Too many failed attempts", problem.GetProperty("title").GetString());
    }

    private async Task CreateUserAsync(string email, string password)
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

        if (await userManager.FindByEmailAsync(email) is null)
        {
            var result = await userManager.CreateAsync(new IdentityUser { UserName = email, Email = email }, password);
            Assert.True(result.Succeeded);
        }
    }
}
