using Replenishment.Application.Common;

namespace Replenishment.Application.Runs;

public interface IRunService
{
    /// <summary>A page of the run history, newest first. Page and page size must already be validated.</summary>
    Task<PagedResult<RunSummary>> GetHistoryAsync(int page, int pageSize, CancellationToken cancellationToken);

    /// <summary>The review of one run, or null when the run does not exist.</summary>
    Task<RunReview?> GetReviewAsync(string runCode, bool exceptionsOnly, CancellationToken cancellationToken);
}
