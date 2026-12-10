using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Replenishment.Api.Tests.Infrastructure;

namespace Replenishment.Api.Tests;

/// <summary>Run history paging and the R-102 review, read from the seeded PostgreSQL database.</summary>
[Collection(ApiCollection.Name)]
public class RunsTests
{
    private readonly ApiFactory _factory;

    public RunsTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task History_uses_default_paging_and_lists_newest_first()
    {
        var client = await _factory.CreateAdminClientAsync();

        var history = await client.GetFromJsonAsync<JsonElement>("/api/runs");

        Assert.Equal(1, history.GetProperty("page").GetInt32());
        Assert.Equal(10, history.GetProperty("pageSize").GetInt32());
        Assert.Equal(2, history.GetProperty("totalCount").GetInt32());
        Assert.Equal(1, history.GetProperty("totalPages").GetInt32());

        var items = history.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(["R-102", "R-101"], items.Select(item => item.GetProperty("runCode").GetString()));
        Assert.Equal("2026-09-14", items[0].GetProperty("runDate").GetString());
        Assert.Equal(5, items[0].GetProperty("totalAllocatedUnits").GetInt32());
    }

    [Fact]
    public async Task Second_page_of_one_returns_the_older_run()
    {
        var client = await _factory.CreateAdminClientAsync();

        var history = await client.GetFromJsonAsync<JsonElement>("/api/runs?page=2&pageSize=1");

        Assert.Equal(2, history.GetProperty("totalPages").GetInt32());
        var item = Assert.Single(history.GetProperty("items").EnumerateArray());
        Assert.Equal("R-101", item.GetProperty("runCode").GetString());
    }

    [Fact]
    public async Task Page_past_the_end_is_empty()
    {
        var client = await _factory.CreateAdminClientAsync();

        var history = await client.GetFromJsonAsync<JsonElement>("/api/runs?page=5");

        Assert.Empty(history.GetProperty("items").EnumerateArray());
        Assert.Equal(2, history.GetProperty("totalCount").GetInt32());
    }

    [Theory]
    [InlineData("page=0", "page")]
    [InlineData("pageSize=0", "pageSize")]
    [InlineData("pageSize=51", "pageSize")]
    public async Task Paging_outside_the_limits_returns_400(string query, string errorKey)
    {
        var client = await _factory.CreateAdminClientAsync();

        var response = await client.GetAsync($"/api/runs?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problem.GetProperty("errors").TryGetProperty(errorKey, out _));
    }

    // Brief acceptance: R-102 has 3 gaps and 5 allocated units; G-01's two batches count against one shortfall.
    [Fact]
    public async Task Review_of_R102_matches_the_brief()
    {
        var client = await _factory.CreateAdminClientAsync();

        var review = await client.GetFromJsonAsync<JsonElement>("/api/runs/R-102");

        Assert.Equal(3, review.GetProperty("gapCount").GetInt32());
        Assert.Equal(11, review.GetProperty("totalShortfall").GetInt32());
        Assert.Equal(5, review.GetProperty("totalAllocatedUnits").GetInt32());
        Assert.Equal(6, review.GetProperty("totalRemainingUnits").GetInt32());
        Assert.Equal(2, review.GetProperty("exceptionCount").GetInt32());

        var gaps = review.GetProperty("gaps").EnumerateArray().ToDictionary(gap => gap.GetProperty("gapCode").GetString()!);
        AssertGap(gaps["G-01"], shortfall: 5, allocated: 3, remaining: 2, "PartiallyFilled");
        AssertGap(gaps["G-02"], shortfall: 2, allocated: 2, remaining: 0, "Filled");
        AssertGap(gaps["G-03"], shortfall: 4, allocated: 0, remaining: 4, "Unfilled");
    }

    [Fact]
    public async Task Exceptions_filter_keeps_G01_and_G03_and_whole_run_totals()
    {
        var client = await _factory.CreateAdminClientAsync();

        var review = await client.GetFromJsonAsync<JsonElement>("/api/runs/R-102?exceptionsOnly=true");

        Assert.True(review.GetProperty("exceptionsOnly").GetBoolean());
        Assert.Equal(["G-01", "G-03"], review.GetProperty("gaps").EnumerateArray().Select(gap => gap.GetProperty("gapCode").GetString()));
        Assert.Equal(3, review.GetProperty("gapCount").GetInt32());
        Assert.Equal(5, review.GetProperty("totalAllocatedUnits").GetInt32());
    }

    [Fact]
    public async Task Run_code_is_not_case_sensitive()
    {
        var client = await _factory.CreateAdminClientAsync();

        var review = await client.GetFromJsonAsync<JsonElement>("/api/runs/r-102");

        Assert.Equal("R-102", review.GetProperty("runCode").GetString());
    }

    [Fact]
    public async Task Unknown_run_returns_404_problem_details()
    {
        var client = await _factory.CreateAdminClientAsync();

        var response = await client.GetAsync("/api/runs/R-999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(404, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrEmpty(problem.GetProperty("correlationId").GetString()));
    }

    private static void AssertGap(JsonElement gap, int shortfall, int allocated, int remaining, string status)
    {
        Assert.Equal(shortfall, gap.GetProperty("shortfall").GetInt32());
        Assert.Equal(allocated, gap.GetProperty("allocatedUnits").GetInt32());
        Assert.Equal(remaining, gap.GetProperty("remainingUnits").GetInt32());
        Assert.Equal(status, gap.GetProperty("status").GetString());
    }
}
