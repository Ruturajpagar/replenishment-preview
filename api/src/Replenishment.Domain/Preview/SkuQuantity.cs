namespace Replenishment.Domain.Preview;

/// <summary>A SKU code with a number of units (an earlier allocation, warehouse stock or a new allocation).</summary>
public class SkuQuantity
{
    public string Sku { get; init; } = string.Empty;

    public int Units { get; init; }
}
