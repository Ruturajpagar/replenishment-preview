namespace Replenishment.Domain.Preview;

/// <summary>The outcome of a replenishment preview for one gap.</summary>
public class PreviewResult
{
    /// <summary>Newly allocated units per SKU, in the order the SKUs were first chosen.</summary>
    public IReadOnlyList<SkuQuantity> NewAllocations { get; init; } = [];

    /// <summary>Total of the new allocations.</summary>
    public int TotalNewUnits { get; init; }

    /// <summary>Units of the shortfall that the preview could not fill.</summary>
    public int UnitsStillNeeded { get; init; }

    /// <summary>Why the preview stopped early; null when the shortfall was filled.</summary>
    public PreviewStopReason? StopReason { get; init; }
}
