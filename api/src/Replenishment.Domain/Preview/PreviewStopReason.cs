namespace Replenishment.Domain.Preview;

/// <summary>Why a preview stopped before the shortfall was filled.</summary>
public enum PreviewStopReason
{
    /// <summary>No warehouse SKU has units left and fewer than two units allocated to the store.</summary>
    NoEligibleSku,

    /// <summary>Allocating even one more unit of the chosen SKU would drop the store's SKU breadth below 85%.</summary>
    BreadthLimit,
}
