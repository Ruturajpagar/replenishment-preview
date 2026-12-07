using Replenishment.Domain.Runs;

namespace Replenishment.Domain.Tests.Runs;

public class GapCalculatorTests
{
    // Expected review for R-102 in the brief.
    [Fact]
    public void Multi_batch_gap_is_counted_once_and_partially_filled()
    {
        // G-01: shortfall 5, batches B-401 (2) and B-402 (1)
        var result = GapCalculator.Calculate(5m, [2, 1]);

        Assert.Equal(5, result.Shortfall);
        Assert.Equal(3, result.AllocatedUnits);
        Assert.Equal(2, result.RemainingUnits);
        Assert.Equal(GapStatus.PartiallyFilled, result.Status);
        Assert.True(result.IsException);
    }

    [Fact]
    public void Gap_with_no_units_remaining_is_filled()
    {
        // G-02: shortfall 2, batch B-501 (2)
        var result = GapCalculator.Calculate(2m, [2]);

        Assert.Equal(2, result.Shortfall);
        Assert.Equal(2, result.AllocatedUnits);
        Assert.Equal(0, result.RemainingUnits);
        Assert.Equal(GapStatus.Filled, result.Status);
        Assert.False(result.IsException);
    }

    [Fact]
    public void Gap_with_no_allocations_is_unfilled()
    {
        // G-03: shortfall 4, no batch rows
        var result = GapCalculator.Calculate(4m, []);

        Assert.Equal(4, result.Shortfall);
        Assert.Equal(0, result.AllocatedUnits);
        Assert.Equal(4, result.RemainingUnits);
        Assert.Equal(GapStatus.Unfilled, result.Status);
        Assert.True(result.IsException);
    }

    [Fact]
    public void Zero_unit_batch_row_counts_as_no_allocation()
    {
        var result = GapCalculator.Calculate(4m, [0]);

        Assert.Equal(GapStatus.Unfilled, result.Status);
    }

    [Theory]
    [InlineData(4.1, 5)]
    [InlineData(4.9, 5)]
    [InlineData(5.0, 5)]
    [InlineData(0.2, 1)]
    public void Original_shortfall_is_rounded_up_to_a_whole_unit(double original, int expected)
    {
        var result = GapCalculator.Calculate((decimal)original, []);

        Assert.Equal(expected, result.Shortfall);
    }

    [Fact]
    public void Fractional_shortfall_is_rounded_up_before_allocations_are_subtracted()
    {
        // 4.2 rounds up to 5, so 4 allocated units leave 1 remaining.
        var result = GapCalculator.Calculate(4.2m, [4]);

        Assert.Equal(5, result.Shortfall);
        Assert.Equal(1, result.RemainingUnits);
        Assert.Equal(GapStatus.PartiallyFilled, result.Status);
    }

    [Fact]
    public void Remaining_units_never_go_below_zero()
    {
        var result = GapCalculator.Calculate(2m, [2, 3]);

        Assert.Equal(5, result.AllocatedUnits);
        Assert.Equal(0, result.RemainingUnits);
        Assert.Equal(GapStatus.Filled, result.Status);
    }

    [Fact]
    public void Zero_shortfall_is_filled()
    {
        var result = GapCalculator.Calculate(0m, []);

        Assert.Equal(GapStatus.Filled, result.Status);
    }

    [Fact]
    public void Negative_shortfall_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => GapCalculator.Calculate(-1m, []));
    }

    [Fact]
    public void Negative_batch_units_are_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => GapCalculator.Calculate(5m, [2, -1]));
    }
}
