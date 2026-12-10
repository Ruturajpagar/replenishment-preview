using Replenishment.Application.Runs;
using Replenishment.Domain.Entities;

namespace Replenishment.Application.Tests.Runs;

/// <summary>
/// In-memory stand-in for the EF Core repository, so RunService is tested without a database.
/// It also records the paging values the service asked for.
/// </summary>
public class FakeAllocationRunRepository : IAllocationRunRepository
{
    private readonly List<AllocationRun> _runs;

    public FakeAllocationRunRepository(List<AllocationRun> runs)
    {
        _runs = runs;
    }

    public int LastSkip { get; private set; }

    public int LastTake { get; private set; }

    public Task<int> CountAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(_runs.Count);
    }

    public Task<List<RunSummary>> GetPageAsync(int skip, int take, CancellationToken cancellationToken)
    {
        LastSkip = skip;
        LastTake = take;

        var page = _runs
            .OrderByDescending(run => run.RunDate)
            .ThenByDescending(run => run.Id)
            .Skip(skip)
            .Take(take)
            .Select(run => new RunSummary
            {
                RunCode = run.RunCode,
                RunDate = run.RunDate,
                TotalAllocatedUnits = run.Gaps.SelectMany(gap => gap.Batches).Sum(batch => batch.Units),
            })
            .ToList();

        return Task.FromResult(page);
    }

    public Task<AllocationRun?> GetWithGapsAsync(string runCode, CancellationToken cancellationToken)
    {
        return Task.FromResult(_runs.FirstOrDefault(run => run.RunCode == runCode));
    }
}
