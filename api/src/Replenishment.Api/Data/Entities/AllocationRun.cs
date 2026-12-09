namespace Replenishment.Api.Data.Entities;

/// <summary>One allocation run, e.g. R-102 on 14 Sep 2026. A run has many gaps.</summary>
public class AllocationRun
{
    public int Id { get; set; }

    /// <summary>Business id shown to users, e.g. "R-102". Unique.</summary>
    public string RunCode { get; set; } = string.Empty;

    public DateOnly RunDate { get; set; }

    public List<Gap> Gaps { get; set; } = [];
}
