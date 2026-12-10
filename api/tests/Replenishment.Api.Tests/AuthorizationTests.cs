using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Replenishment.Api.Tests.Infrastructure;

namespace Replenishment.Api.Tests;

/// <summary>Every feature endpoint: 401 when signed out, 403 for a Viewer, allowed for an Admin.</summary>
[Collection(ApiCollection.Name)]
public class AuthorizationTests
{
    private readonly ApiFactory _factory;

    public AuthorizationTests(ApiFactory factory)
    {
        _factory = factory;
    }

    public static TheoryData<string, string> FeatureEndpoints => new()
    {
        { "GET", "/api/runs" },
        { "GET", "/api/runs/R-102" },
        { "POST", "/api/preview" },
    };

    [Theory]
    [MemberData(nameof(FeatureEndpoints))]
    public async Task Signed_out_caller_gets_401_problem_details(string method, string path)
    {
        var client = _factory.CreateBrowserClient();

        var response = await SendAsync(client, method, path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        await AssertProblemDetailsAsync(response, 401);
    }

    [Theory]
    [MemberData(nameof(FeatureEndpoints))]
    public async Task Viewer_gets_403_problem_details(string method, string path)
    {
        var client = await _factory.CreateViewerClientAsync();

        var response = await SendAsync(client, method, path);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        await AssertProblemDetailsAsync(response, 403);
    }

    [Theory]
    [MemberData(nameof(FeatureEndpoints))]
    public async Task Admin_is_allowed(string method, string path)
    {
        var client = await _factory.CreateAdminClientAsync();

        var response = await SendAsync(client, method, path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Health_check_needs_no_sign_in()
    {
        var client = _factory.CreateBrowserClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, string method, string path)
    {
        // A valid preview body, so only the caller's role decides the answer.
        return method == "POST"
            ? client.PostAsJsonAsync(path, new { remainingShortfall = 1, earlierAllocations = Array.Empty<object>(), warehouseStock = new[] { new { sku = "A", units = 1 } } })
            : client.GetAsync(path);
    }

    private static async Task AssertProblemDetailsAsync(HttpResponseMessage response, int status)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(status, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrEmpty(problem.GetProperty("correlationId").GetString()));
    }
}
