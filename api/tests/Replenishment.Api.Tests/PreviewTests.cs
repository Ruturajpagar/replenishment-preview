using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Replenishment.Api.Tests.Infrastructure;

namespace Replenishment.Api.Tests;

/// <summary>POST /api/preview over HTTP: the brief's examples and the 400 validation answers.</summary>
[Collection(ApiCollection.Name)]
public class PreviewTests
{
    private readonly ApiFactory _factory;

    public PreviewTests(ApiFactory factory)
    {
        _factory = factory;
    }

    // Brief example "Breadth stops an unfinished gap".
    [Fact]
    public async Task Breadth_stops_an_unfinished_gap()
    {
        var client = await _factory.CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync("/api/preview", new
        {
            remainingShortfall = 5,
            earlierAllocations = Array.Empty<object>(),
            warehouseStock = new[] { Sku("A", 3), Sku("B", 3), Sku("C", 3) },
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertAllocations(result, ("A", 1), ("B", 1), ("C", 1));
        Assert.Equal(3, result.GetProperty("totalNewUnits").GetInt32());
        Assert.Equal(2, result.GetProperty("unitsStillNeeded").GetInt32());
        Assert.Equal("BreadthLimit", result.GetProperty("stopReason").GetString());
    }

    // Brief example "A repeat is allowed when breadth holds".
    [Fact]
    public async Task Repeat_is_allowed_while_breadth_holds()
    {
        var client = await _factory.CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync("/api/preview", new
        {
            remainingShortfall = 2,
            earlierAllocations = new[] { Sku("A", 1), Sku("B", 1), Sku("C", 1), Sku("D", 1), Sku("E", 1), Sku("F", 1) },
            warehouseStock = new[] { Sku("A", 3), Sku("B", 3) },
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertAllocations(result, ("A", 1));
        Assert.Equal(1, result.GetProperty("unitsStillNeeded").GetInt32());
        Assert.Equal("BreadthLimit", result.GetProperty("stopReason").GetString());
    }

    [Fact]
    public async Task Invalid_values_return_400_with_every_error()
    {
        var client = await _factory.CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync("/api/preview", new
        {
            remainingShortfall = -1,
            earlierAllocations = new[] { Sku("A", 3) },
            warehouseStock = new[] { Sku("B", 1), Sku("b", 1) },
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = await ReadErrorKeysAsync(response);
        Assert.Contains("remainingShortfall", errors);
        Assert.Contains("earlierAllocations[0].units", errors);
        Assert.Contains("warehouseStock[1].sku", errors);
    }

    [Fact]
    public async Task Missing_fields_return_400()
    {
        var client = await _factory.CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync("/api/preview", new { warehouseStock = new[] { new { sku = "A" } } });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = await ReadErrorKeysAsync(response);
        Assert.Contains("remainingShortfall", errors);
        Assert.Contains("earlierAllocations", errors);
        Assert.Contains("warehouseStock[0].units", errors);
    }

    [Fact]
    public async Task Fractional_units_return_400()
    {
        var client = await _factory.CreateAdminClientAsync();
        var body = """{ "remainingShortfall": 1.5, "earlierAllocations": [], "warehouseStock": [{ "sku": "A", "units": 1 }] }""";

        var response = await client.PostAsync("/api/preview", new StringContent(body, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static object Sku(string sku, int units) => new { sku, units };

    private static void AssertAllocations(JsonElement result, params (string Sku, int Units)[] expected)
    {
        var actual = result.GetProperty("newAllocations").EnumerateArray()
            .Select(item => (item.GetProperty("sku").GetString()!, item.GetProperty("units").GetInt32()));
        Assert.Equal(expected, actual);
    }

    private static async Task<List<string>> ReadErrorKeysAsync(HttpResponseMessage response)
    {
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        return problem.GetProperty("errors").EnumerateObject().Select(error => error.Name).ToList();
    }
}
