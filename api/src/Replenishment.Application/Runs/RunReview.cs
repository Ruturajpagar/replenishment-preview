namespace Replenishment.Application.Runs;

/// <summary>
/// The run review. Totals and status counts always cover the whole run;
/// only <see cref="Gaps"/> is reduced when the exceptions filter is on.
/// </summary>
public class RunReview
{
    public string RunCode { get; init; } = string.Empty;

    public DateOnly RunDate { get; init; }

    public int GapCount { get; init; }

    public int TotalShortfall { get; init; }

    public int TotalAllocatedUnits { get; init; }

    public int TotalRemainingUnits { get; init; }

    public int FilledCount { get; init; }

    public int PartiallyFilledCount { get; init; }

    public int UnfilledCount { get; init; }

    public int ExceptionCount { get; init; }

    public bool ExceptionsOnly { get; init; }

    public List<GapRow> Gaps { get; init; } = [];
}
