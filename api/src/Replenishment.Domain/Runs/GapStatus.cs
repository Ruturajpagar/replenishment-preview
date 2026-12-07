namespace Replenishment.Domain.Runs;

/// <summary>How far a replenishment gap was covered by its batch allocations.</summary>
public enum GapStatus
{
    /// <summary>No units remain.</summary>
    Filled,

    /// <summary>Some units were allocated, but some remain.</summary>
    PartiallyFilled,

    /// <summary>Units remain and none were allocated.</summary>
    Unfilled,
}
