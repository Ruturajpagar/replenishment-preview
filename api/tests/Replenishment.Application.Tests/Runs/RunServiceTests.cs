using Microsoft.Extensions.Logging.Abstractions;
using Replenishment.Application.Runs;
using Replenishment.Domain.Entities;
using Replenishment.Domain.Runs;

namespace Replenishment.Application.Tests.Runs;

public class RunServiceTests
{
    // Brief acceptance: R-102 has 3 gaps and 5 allocated units; the exceptions filter shows G-01 and G-03.
    [Fact]
    public async Task Review_of_R102_matches_the_brief()
    {
        var service = new RunService(new FakeAllocationRunRepository(BriefRuns()), NullLogger<RunService>.Instance);

        var review = await service.GetReviewAsync("R-102", exceptionsOnly: false, CancellationToken.None);

        Assert.NotNull(review);
        Assert.Equal(3, review.GapCount);
        Assert.Equal(11, review.TotalShortfall);      // 5 + 2 + 4
        Assert.Equal(5, review.TotalAllocatedUnits);  // 2 + 1 + 2
        Assert.Equal(6, review.TotalRemainingUnits);  // 2 + 0 + 4
        Assert.Equal(1, review.FilledCount);
        Assert.Equal(1, review.PartiallyFilledCount);
        Assert.Equal(1, review.UnfilledCount);
        Assert.Equal(2, review.ExceptionCount);
    }

    // Multi-batch calculation: G-01 has two batches (2 + 1) against a shortfall of 5, counted once.
    [Fact]
    public async Task Gap_with_two_batches_counts_its_shortfall_once()
    {
        var service = new RunService(new FakeAllocationRunRepository(BriefRuns()), NullLogger<RunService>.Instance);

        var review = await service.GetReviewAsync("R-102", exceptionsOnly: false, CancellationToken.None);

        var g01 = Assert.Single(review!.Gaps, gap => gap.GapCode == "G-01");
        Assert.Equal(5, g01.Shortfall);
        Assert.Equal(3, g01.AllocatedUnits);
        Assert.Equal(2, g01.RemainingUnits);
        Assert.Equal(GapStatus.PartiallyFilled, g01.Status);
    }

    [Fact]
    public async Task Exceptions_filter_keeps_only_partially_filled_and_unfilled_gaps_but_not_the_totals()
    {
        var service = new RunService(new FakeAllocationRunRepository(BriefRuns()), NullLogger<RunService>.Instance);

        var review = await service.GetReviewAsync("R-102", exceptionsOnly: true, CancellationToken.None);

        Assert.Equal(["G-01", "G-03"], review!.Gaps.Select(gap => gap.GapCode));
        Assert.True(review.ExceptionsOnly);

        // Totals and counts still cover the whole run.
        Assert.Equal(3, review.GapCount);
        Assert.Equal(5, review.TotalAllocatedUnits);
        Assert.Equal(1, review.FilledCount);
    }

    [Fact]
    public async Task Run_code_is_matched_without_regard_to_case_or_spaces()
    {
        var service = new RunService(new FakeAllocationRunRepository(BriefRuns()), NullLogger<RunService>.Instance);

        var review = await service.GetReviewAsync(" r-102 ", exceptionsOnly: false, CancellationToken.None);

        Assert.Equal("R-102", review!.RunCode);
    }

    [Fact]
    public async Task Unknown_run_returns_null()
    {
        var service = new RunService(new FakeAllocationRunRepository(BriefRuns()), NullLogger<RunService>.Instance);

        var review = await service.GetReviewAsync("R-999", exceptionsOnly: false, CancellationToken.None);

        Assert.Null(review);
    }

    [Fact]
    public async Task History_is_newest_first_with_total_units()
    {
        var service = new RunService(new FakeAllocationRunRepository(BriefRuns()), NullLogger<RunService>.Instance);

        var history = await service.GetHistoryAsync(page: 1, pageSize: 10, CancellationToken.None);

        Assert.Equal(["R-102", "R-101"], history.Items.Select(run => run.RunCode));
        Assert.Equal([5, 1], history.Items.Select(run => run.TotalAllocatedUnits));
        Assert.Equal(2, history.TotalCount);
        Assert.Equal(1, history.TotalPages);
    }

    [Fact]
    public async Task History_page_two_skips_the_first_page()
    {
        var repository = new FakeAllocationRunRepository(BriefRuns());
        var service = new RunService(repository, NullLogger<RunService>.Instance);

        var history = await service.GetHistoryAsync(page: 2, pageSize: 1, CancellationToken.None);

        Assert.Equal(1, repository.LastSkip);
        Assert.Equal(1, repository.LastTake);
        Assert.Equal("R-101", Assert.Single(history.Items).RunCode);
        Assert.Equal(2, history.TotalPages);
    }

    [Fact]
    public async Task Empty_history_has_no_items_and_no_pages()
    {
        var service = new RunService(new FakeAllocationRunRepository([]), NullLogger<RunService>.Instance);

        var history = await service.GetHistoryAsync(page: 1, pageSize: 10, CancellationToken.None);

        Assert.Empty(history.Items);
        Assert.Equal(0, history.TotalCount);
        Assert.Equal(0, history.TotalPages);
    }

    /// <summary>The brief's seed table, as entities.</summary>
    private static List<AllocationRun> BriefRuns()
    {
        return
        [
            new AllocationRun
            {
                Id = 2,
                RunCode = "R-102",
                RunDate = new DateOnly(2026, 9, 14),
                Gaps =
                [
                    Gap("G-01", "A", "X", "Frames", 5, ("B-401", 2), ("B-402", 1)),
                    Gap("G-02", "B", "X", "Frames", 2, ("B-501", 2)),
                    Gap("G-03", "C", "Y", "Sunglasses", 4),
                ],
            },
            new AllocationRun
            {
                Id = 1,
                RunCode = "R-101",
                RunDate = new DateOnly(2026, 9, 13),
                Gaps = [Gap("G-01", "D", "Z", "Frames", 1, ("B-601", 1))],
            },
        ];
    }

    private static Gap Gap(string code, string store, string brand, string type, decimal shortfall, params (string Code, int Units)[] batches)
    {
        return new Gap
        {
            GapCode = code,
            StoreCode = store,
            Brand = brand,
            ProductType = type,
            Shortfall = shortfall,
            Batches = batches.Select(batch => new AllocationBatch { BatchCode = batch.Code, Units = batch.Units }).ToList(),
        };
    }
}
