namespace Replenishment.Domain.Runs;

/// <summary>
/// Applies the brief's gap rules. A gap is counted once, however many batch rows it has:
/// the original shortfall is rounded up to a whole unit, the batch units are summed and
/// subtracted, and the remainder never goes below zero.
/// </summary>
public static class GapCalculator
{
    /// <param name="originalShortfall">Shortfall as saved on the gap; may be fractional.</param>
    /// <param name="batchUnits">Units of each batch row of the gap; empty when nothing was allocated.</param>
    public static GapResult Calculate(decimal originalShortfall, IEnumerable<int> batchUnits)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(originalShortfall);
        ArgumentNullException.ThrowIfNull(batchUnits);

        var shortfall = checked((int)Math.Ceiling(originalShortfall));

        var allocated = 0;
        foreach (var units in batchUnits)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(units, nameof(batchUnits));
            allocated = checked(allocated + units);
        }

        var remaining = Math.Max(0, shortfall - allocated);

        var status = remaining == 0 ? GapStatus.Filled
            : allocated == 0 ? GapStatus.Unfilled
            : GapStatus.PartiallyFilled;

        return new GapResult
        {
            Shortfall = shortfall,
            AllocatedUnits = allocated,
            RemainingUnits = remaining,
            Status = status,
        };
    }
}
