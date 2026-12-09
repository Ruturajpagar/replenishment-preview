namespace Replenishment.Api.Data.Entities;

/// <summary>
/// A shortfall for one store, brand and product type inside a run, e.g. G-01 = store A / brand X / Frames, short 5.
/// The shortfall is stored once per gap, so it is never counted twice when the gap has several batches.
/// </summary>
public class Gap
{
    public int Id { get; set; }

    public int AllocationRunId { get; set; }

    public AllocationRun AllocationRun { get; set; } = null!;

    /// <summary>Business id inside the run, e.g. "G-01". Unique per run (G-01 exists in both R-101 and R-102).</summary>
    public string GapCode { get; set; } = string.Empty;

    public string StoreCode { get; set; } = string.Empty;

    public string Brand { get; set; } = string.Empty;

    public string ProductType { get; set; } = string.Empty;

    /// <summary>Units short as recorded; may be fractional. Rounded up when the gap is calculated.</summary>
    public decimal Shortfall { get; set; }

    public List<AllocationBatch> Batches { get; set; } = [];
}
