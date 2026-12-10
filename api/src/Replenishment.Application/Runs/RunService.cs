using Replenishment.Application.Common;
using Replenishment.Domain.Runs;

namespace Replenishment.Application.Runs;

public class RunService : IRunService
{
    private readonly IAllocationRunRepository _repository;

    public RunService(IAllocationRunRepository repository)
    {
        _repository = repository;
    }

    public async Task<PagedResult<RunSummary>> GetHistoryAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        var totalCount = await _repository.CountAsync(cancellationToken);
        var items = await _repository.GetPageAsync((page - 1) * pageSize, pageSize, cancellationToken);

        return new PagedResult<RunSummary>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
        };
    }

    public async Task<RunReview?> GetReviewAsync(string runCode, bool exceptionsOnly, CancellationToken cancellationToken)
    {
        // Run codes are stored upper-case ("R-102"), so "r-102" finds the same run.
        var run = await _repository.GetWithGapsAsync(runCode.Trim().ToUpperInvariant(), cancellationToken);
        if (run is null)
        {
            return null;
        }

        // Each gap is calculated once by the domain rule: shortfall counted once and rounded up,
        // allocated = sum of its batches, remaining = max(0, shortfall - allocated), then the status.
        var rows = new List<GapRow>();
        foreach (var gap in run.Gaps)
        {
            var result = GapCalculator.Calculate(gap.Shortfall, gap.Batches.Select(batch => batch.Units));

            rows.Add(new GapRow
            {
                GapCode = gap.GapCode,
                StoreCode = gap.StoreCode,
                Brand = gap.Brand,
                ProductType = gap.ProductType,
                Shortfall = result.Shortfall,
                AllocatedUnits = result.AllocatedUnits,
                RemainingUnits = result.RemainingUnits,
                Status = result.Status,
                IsException = result.IsException,
            });
        }

        // Totals and counts come from all rows, before the exceptions filter is applied.
        return new RunReview
        {
            RunCode = run.RunCode,
            RunDate = run.RunDate,
            GapCount = rows.Count,
            TotalShortfall = rows.Sum(row => row.Shortfall),
            TotalAllocatedUnits = rows.Sum(row => row.AllocatedUnits),
            TotalRemainingUnits = rows.Sum(row => row.RemainingUnits),
            FilledCount = rows.Count(row => row.Status == GapStatus.Filled),
            PartiallyFilledCount = rows.Count(row => row.Status == GapStatus.PartiallyFilled),
            UnfilledCount = rows.Count(row => row.Status == GapStatus.Unfilled),
            ExceptionCount = rows.Count(row => row.IsException),
            ExceptionsOnly = exceptionsOnly,
            Gaps = exceptionsOnly ? rows.Where(row => row.IsException).ToList() : rows,
        };
    }
}
