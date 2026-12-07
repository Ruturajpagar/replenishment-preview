namespace Replenishment.Domain.Runs;

/// <summary>The calculated outcome for one gap.</summary>
public class GapResult
{
    /// <summary>Original shortfall rounded up to a whole unit.</summary>
    public int Shortfall { get; init; }

    /// <summary>Sum of units across all batch rows of the gap.</summary>
    public int AllocatedUnits { get; init; }

    /// <summary>Shortfall minus allocated units, never below zero.</summary>
    public int RemainingUnits { get; init; }

    /// <summary>Filled, partially filled or unfilled.</summary>
    public GapStatus Status { get; init; }

    /// <summary>True for the gaps the exceptions filter shows (partially filled and unfilled).</summary>
    public bool IsException => Status != GapStatus.Filled;
}
