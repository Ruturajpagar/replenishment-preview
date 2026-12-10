using Microsoft.Extensions.Logging.Abstractions;
using Replenishment.Application.Preview;
using Replenishment.Domain.Preview;

namespace Replenishment.Application.Tests.Preview;

public class PreviewServiceTests
{
    private readonly PreviewService _service = new(NullLogger<PreviewService>.Instance);

    [Fact]
    public void Valid_request_returns_the_calculated_preview()
    {
        // Brief example 1: need 5, nothing earlier, A/B/C with 3 units each.
        var outcome = _service.Preview(5, [], [Sku("A", 3), Sku("B", 3), Sku("C", 3)]);

        Assert.True(outcome.IsValid);
        Assert.NotNull(outcome.Result);
        Assert.Equal(3, outcome.Result.TotalNewUnits);
        Assert.Equal(2, outcome.Result.UnitsStillNeeded);
        Assert.Equal(PreviewStopReason.BreadthLimit, outcome.Result.StopReason);
    }

    [Fact]
    public void Invalid_request_returns_errors_and_no_result()
    {
        var outcome = _service.Preview(1, [Sku("A", 3)], [Sku("B", 1), Sku("b", 1)]);

        Assert.False(outcome.IsValid);
        Assert.Null(outcome.Result);
        Assert.Equal(["earlierAllocations[0].units", "warehouseStock[1].sku"], outcome.Errors.Select(error => error.Field));
    }

    private static SkuQuantity Sku(string sku, int units) => new() { Sku = sku, Units = units };
}
