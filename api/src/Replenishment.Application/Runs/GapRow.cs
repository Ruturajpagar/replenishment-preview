using Replenishment.Domain.Runs;

namespace Replenishment.Application.Runs;

/// <summary>One gap in the run review, with the values calculated by the domain GapCalculator.</summary>
public class GapRow
{
    public string GapCode { get; init; } = string.Empty;

    public string StoreCode { get; init; } = string.Empty;

    public string Brand { get; init; } = string.Empty;

    public string ProductType { get; init; } = string.Empty;

    /// <summary>Shortfall rounded up to a whole unit.</summary>
    public int Shortfall { get; init; }

    public int AllocatedUnits { get; init; }

    public int RemainingUnits { get; init; }

    public GapStatus Status { get; init; }

    /// <summary>True for Partially filled and Unfilled gaps; these are the rows the exceptions filter keeps.</summary>
    public bool IsException { get; init; }
}
