namespace Replenishment.Api.Data.Entities;

/// <summary>Units sent to a gap in one batch, e.g. B-401 sent 2 units to G-01. A gap can have zero, one or many batches.</summary>
public class AllocationBatch
{
    public int Id { get; set; }

    public int GapId { get; set; }

    public Gap Gap { get; set; } = null!;

    public string BatchCode { get; set; } = string.Empty;

    public int Units { get; set; }
}
