using Replenishment.Domain.Entities;

namespace Replenishment.Application.Runs;

/// <summary>
/// Reads allocation runs. The Application layer depends on this interface only;
/// the EF Core implementation lives in Infrastructure, so services can be tested without a database.
/// </summary>
public interface IAllocationRunRepository
{
    Task<int> CountAsync(CancellationToken cancellationToken);

    /// <summary>A page of runs, newest first (run date, then id as a tie-breaker so paging is stable).</summary>
    Task<List<RunSummary>> GetPageAsync(int skip, int take, CancellationToken cancellationToken);

    /// <summary>The run with its gaps and their batches, or null when no run has that code.</summary>
    Task<AllocationRun?> GetWithGapsAsync(string runCode, CancellationToken cancellationToken);
}
