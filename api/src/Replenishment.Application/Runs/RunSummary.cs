namespace Replenishment.Application.Runs;

/// <summary>One row of the run history: the run and the total units allocated across all its gaps.</summary>
public class RunSummary
{
    public string RunCode { get; init; } = string.Empty;

    public DateOnly RunDate { get; init; }

    public int TotalAllocatedUnits { get; init; }
}
