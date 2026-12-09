using Microsoft.EntityFrameworkCore;
using Replenishment.Domain.Entities;

namespace Replenishment.Infrastructure.Persistence.Seeding;

/// <summary>
/// Loads the sample runs from the assessment brief (R-101 and R-102).
/// EF Core calls this after migrations are applied (dotnet ef database update, or Database.Migrate()).
/// Only runs that are not in the database yet are added, so running it again never creates duplicates.
/// </summary>
public static class SeedData
{
    /// <summary>Used by the dotnet-ef tool, which seeds synchronously.</summary>
    public static void Seed(DbContext context)
    {
        var dbContext = (AppDbContext)context;
        var existingRunCodes = dbContext.AllocationRuns.Select(run => run.RunCode).ToList();

        AddMissingRuns(dbContext, existingRunCodes);
        dbContext.SaveChanges();
    }

    /// <summary>Used when the application applies migrations at runtime.</summary>
    public static async Task SeedAsync(DbContext context, CancellationToken cancellationToken)
    {
        var dbContext = (AppDbContext)context;
        var existingRunCodes = await dbContext.AllocationRuns.Select(run => run.RunCode).ToListAsync(cancellationToken);

        AddMissingRuns(dbContext, existingRunCodes);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static void AddMissingRuns(AppDbContext dbContext, List<string> existingRunCodes)
    {
        foreach (var run in BriefRuns())
        {
            if (!existingRunCodes.Contains(run.RunCode))
            {
                dbContext.AllocationRuns.Add(run);
            }
        }
    }

    /// <summary>The seed table from the brief. G-01 has two batches; G-03 has none ("none" in the brief).</summary>
    private static List<AllocationRun> BriefRuns()
    {
        return
        [
            new AllocationRun
            {
                RunCode = "R-102",
                RunDate = new DateOnly(2026, 9, 14),
                Gaps =
                [
                    new Gap
                    {
                        GapCode = "G-01", StoreCode = "A", Brand = "X", ProductType = "Frames", Shortfall = 5,
                        Batches =
                        [
                            new AllocationBatch { BatchCode = "B-401", Units = 2 },
                            new AllocationBatch { BatchCode = "B-402", Units = 1 },
                        ],
                    },
                    new Gap
                    {
                        GapCode = "G-02", StoreCode = "B", Brand = "X", ProductType = "Frames", Shortfall = 2,
                        Batches = [new AllocationBatch { BatchCode = "B-501", Units = 2 }],
                    },
                    new Gap
                    {
                        GapCode = "G-03", StoreCode = "C", Brand = "Y", ProductType = "Sunglasses", Shortfall = 4,
                    },
                ],
            },
            new AllocationRun
            {
                RunCode = "R-101",
                RunDate = new DateOnly(2026, 9, 13),
                Gaps =
                [
                    new Gap
                    {
                        GapCode = "G-01", StoreCode = "D", Brand = "Z", ProductType = "Frames", Shortfall = 1,
                        Batches = [new AllocationBatch { BatchCode = "B-601", Units = 1 }],
                    },
                ],
            },
        ];
    }
}
