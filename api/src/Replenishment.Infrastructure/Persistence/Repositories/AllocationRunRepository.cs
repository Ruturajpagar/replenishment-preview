using Microsoft.EntityFrameworkCore;
using Replenishment.Application.Runs;
using Replenishment.Domain.Entities;

namespace Replenishment.Infrastructure.Persistence.Repositories;

public class AllocationRunRepository : IAllocationRunRepository
{
    private readonly AppDbContext _dbContext;

    public AllocationRunRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<int> CountAsync(CancellationToken cancellationToken)
    {
        return _dbContext.AllocationRuns.CountAsync(cancellationToken);
    }

    public Task<List<RunSummary>> GetPageAsync(int skip, int take, CancellationToken cancellationToken)
    {
        // Read-only query: AsNoTracking skips change tracking. The total is summed in the database, not in memory.
        return _dbContext.AllocationRuns
            .AsNoTracking()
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
            .ToListAsync(cancellationToken);
    }

    public Task<AllocationRun?> GetWithGapsAsync(string runCode, CancellationToken cancellationToken)
    {
        return _dbContext.AllocationRuns
            .AsNoTracking()
            .Include(run => run.Gaps.OrderBy(gap => gap.GapCode))
                .ThenInclude(gap => gap.Batches)
            // One query per collection (run, gaps, batches) instead of one big join that repeats the run on every row.
            .AsSplitQuery()
            .FirstOrDefaultAsync(run => run.RunCode == runCode, cancellationToken);
    }
}
