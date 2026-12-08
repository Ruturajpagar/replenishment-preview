using Replenishment.Domain.Preview;

namespace Replenishment.Domain.Tests.Preview;

public class PreviewCalculatorTests
{
    [Fact]
    public void Zero_shortfall_returns_no_new_units_and_no_stop_reason()
    {
        var result = PreviewCalculator.Calculate(0, [], [Sku("A", 3)]);

        Assert.Empty(result.NewAllocations);
        Assert.Equal(0, result.TotalNewUnits);
        Assert.Equal(0, result.UnitsStillNeeded);
        Assert.Null(result.StopReason);
    }

    [Fact]
    public void Highest_ranked_sku_is_chosen_first()
    {
        var result = PreviewCalculator.Calculate(1, [], [Sku("A", 3), Sku("B", 3)]);

        AssertAllocations(result, ("A", 1));
        Assert.Null(result.StopReason);
    }

    [Fact]
    public void Ranked_order_is_followed_not_alphabetical_order()
    {
        // Each SKU has one unit, so the preview moves down the ranked list: C, then A.
        var result = PreviewCalculator.Calculate(2, [], [Sku("C", 1), Sku("A", 1), Sku("B", 1)]);

        AssertAllocations(result, ("C", 1), ("A", 1));
        Assert.Equal(2, result.TotalNewUnits);
        Assert.Equal(0, result.UnitsStillNeeded);
        Assert.Null(result.StopReason);
    }

    [Fact]
    public void Sku_with_nothing_allocated_is_chosen_before_a_repeat()
    {
        // A already has one unit at the store, so B (nothing allocated) is chosen even though A ranks higher.
        var result = PreviewCalculator.Calculate(1, [Sku("A", 1)], [Sku("A", 3), Sku("B", 3)]);

        AssertAllocations(result, ("B", 1));
    }

    [Fact]
    public void Sku_without_warehouse_units_is_skipped()
    {
        var result = PreviewCalculator.Calculate(1, [], [Sku("A", 0), Sku("B", 3)]);

        AssertAllocations(result, ("B", 1));
    }

    [Fact]
    public void Sku_already_at_two_units_is_not_eligible()
    {
        var result = PreviewCalculator.Calculate(1, [Sku("A", 2)], [Sku("A", 3)]);

        Assert.Empty(result.NewAllocations);
        Assert.Equal(1, result.UnitsStillNeeded);
        Assert.Equal(PreviewStopReason.NoEligibleSku, result.StopReason);
    }

    [Fact]
    public void Earlier_allocations_match_warehouse_skus_without_regard_to_case()
    {
        // "a" at the store is the same SKU as "A" in the warehouse, so A is already at its two-unit cap.
        var result = PreviewCalculator.Calculate(1, [Sku("a", 2)], [Sku("A", 3)]);

        Assert.Equal(PreviewStopReason.NoEligibleSku, result.StopReason);
    }

    [Fact]
    public void Preview_stops_with_no_eligible_sku_when_warehouse_stock_runs_out()
    {
        var result = PreviewCalculator.Calculate(3, [], [Sku("A", 1)]);

        AssertAllocations(result, ("A", 1));
        Assert.Equal(1, result.TotalNewUnits);
        Assert.Equal(2, result.UnitsStillNeeded);
        Assert.Equal(PreviewStopReason.NoEligibleSku, result.StopReason);
    }

    [Fact]
    public void Input_lists_are_not_changed()
    {
        var stock = new List<SkuQuantity> { Sku("A", 1), Sku("B", 1) };

        PreviewCalculator.Calculate(2, [], stock);

        Assert.Equal(1, stock[0].Units);
        Assert.Equal(1, stock[1].Units);
    }

    private static SkuQuantity Sku(string sku, int units) => new() { Sku = sku, Units = units };

    private static void AssertAllocations(PreviewResult result, params (string Sku, int Units)[] expected)
    {
        Assert.Equal(expected, result.NewAllocations.Select(a => (a.Sku, a.Units)).ToArray());
    }
}
