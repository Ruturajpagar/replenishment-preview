using System.Net.Http.Json;
using System.Text.Json;
using Replenishment.Api.Tests.Infrastructure;

namespace Replenishment.Api.Tests;

[Collection(ApiCollection.Name)]
public class CorrelationIdTests
{
    private const string HeaderName = "X-Correlation-ID";

    private readonly ApiFactory _factory;

    public CorrelationIdTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Safe_caller_id_is_returned_in_the_header_and_the_error_body()
    {
        var client = _factory.CreateBrowserClient();
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/runs");
        request.Headers.Add(HeaderName, "support-ticket-42");

        var response = await client.SendAsync(request);

        Assert.Equal("support-ticket-42", Assert.Single(response.Headers.GetValues(HeaderName)));
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("support-ticket-42", problem.GetProperty("correlationId").GetString());
    }

    [Fact]
    public async Task Unsafe_caller_id_is_replaced()
    {
        var client = _factory.CreateBrowserClient();
        var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.TryAddWithoutValidation(HeaderName, "bad id <script>");

        var response = await client.SendAsync(request);

        var returned = Assert.Single(response.Headers.GetValues(HeaderName));
        Assert.NotEqual("bad id <script>", returned);
        Assert.Matches("^[A-Za-z0-9-]{1,64}$", returned);
    }

    [Fact]
    public async Task Request_without_an_id_gets_a_new_one()
    {
        var client = _factory.CreateBrowserClient();

        var response = await client.GetAsync("/health");

        Assert.False(string.IsNullOrEmpty(Assert.Single(response.Headers.GetValues(HeaderName))));
    }
}
