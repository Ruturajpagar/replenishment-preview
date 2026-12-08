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

    // Brief example "Breadth stops an unfinished gap".
    [Fact]
    public void Breadth_rule_stops_an_unfinished_gap()
    {
        // Need 5, nothing earlier, A/B/C with 3 units each. After one of each (3 SKUs / 3 units),
        // a repeat would give 3 SKUs across 4 units = 75%, below 85%.
        var result = PreviewCalculator.Calculate(5, [], [Sku("A", 3), Sku("B", 3), Sku("C", 3)]);

        AssertAllocations(result, ("A", 1), ("B", 1), ("C", 1));
        Assert.Equal(3, result.TotalNewUnits);
        Assert.Equal(2, result.UnitsStillNeeded);
        Assert.Equal(PreviewStopReason.BreadthLimit, result.StopReason);
    }

    // Brief example "A repeat is allowed when breadth holds".
    [Fact]
    public void Repeat_is_allowed_while_breadth_holds()
    {
        // Need 2. Earlier: one unit each of A-F (C-F are not in the warehouse list but still count).
        // One more A: 6 SKUs / 7 units = 85.7%, allowed. A is then at its cap; one B: 6 / 8 = 75%, blocked.
        var earlier = new[] { Sku("A", 1), Sku("B", 1), Sku("C", 1), Sku("D", 1), Sku("E", 1), Sku("F", 1) };

        var result = PreviewCalculator.Calculate(2, earlier, [Sku("A", 3), Sku("B", 3)]);

        AssertAllocations(result, ("A", 1));
        Assert.Equal(1, result.TotalNewUnits);
        Assert.Equal(1, result.UnitsStillNeeded);
        Assert.Equal(PreviewStopReason.BreadthLimit, result.StopReason);
    }

    [Fact]
    public void Exactly_85_percent_breadth_is_allowed()
    {
        // Earlier: 16 SKUs across 19 units. One new SKU X gives 17 SKUs / 20 units = exactly 85%.
        var result = PreviewCalculator.Calculate(1, EarlierSkus(distinct: 16, totalUnits: 19), [Sku("X", 3)]);

        AssertAllocations(result, ("X", 1));
        Assert.Null(result.StopReason);
    }

    [Fact]
    public void Breadth_just_below_85_percent_is_blocked()
    {
        // Earlier: 16 SKUs across 20 units. One new SKU X gives 17 SKUs / 21 units = 80.95%.
        var result = PreviewCalculator.Calculate(1, EarlierSkus(distinct: 16, totalUnits: 20), [Sku("X", 3)]);

        Assert.Empty(result.NewAllocations);
        Assert.Equal(1, result.UnitsStillNeeded);
        Assert.Equal(PreviewStopReason.BreadthLimit, result.StopReason);
    }

    [Fact]
    public void Quantity_is_reduced_until_breadth_holds()
    {
        // Earlier: A-D one unit each. Two units of new SKU X would give 5 SKUs / 6 units = 83% (blocked),
        // one unit gives 5 / 5 = 100% (allowed). A second X is then 5 / 6 again, so the preview stops.
        var earlier = new[] { Sku("A", 1), Sku("B", 1), Sku("C", 1), Sku("D", 1) };

        var result = PreviewCalculator.Calculate(2, earlier, [Sku("X", 3)]);

        AssertAllocations(result, ("X", 1));
        Assert.Equal(1, result.UnitsStillNeeded);
        Assert.Equal(PreviewStopReason.BreadthLimit, result.StopReason);
    }

    private static SkuQuantity Sku(string sku, int units) => new() { Sku = sku, Units = units };

    /// <summary>Earlier allocations of <paramref name="distinct"/> SKUs (S1, S2, ...) adding up to
    /// <paramref name="totalUnits"/>: one unit each, with the extra units as second units on the first SKUs.</summary>
    private static List<SkuQuantity> EarlierSkus(int distinct, int totalUnits)
    {
        var extra = totalUnits - distinct;
        return Enumerable.Range(1, distinct)
            .Select(i => Sku($"S{i}", i <= extra ? 2 : 1))
            .ToList();
    }

    private static void AssertAllocations(PreviewResult result, params (string Sku, int Units)[] expected)
    {
        Assert.Equal(expected, result.NewAllocations.Select(a => (a.Sku, a.Units)).ToArray());
    }
}
