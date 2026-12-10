using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Replenishment.Application.Auth;
using Replenishment.Domain.Entities;

namespace Replenishment.Infrastructure.Persistence.Seeding;

/// <summary>
/// Loads the sample runs from the assessment brief (R-101 and R-102), the Admin and Viewer roles,
/// and the demo users when demo settings are configured (Development only).
/// EF Core calls this after migrations are applied (dotnet ef database update, or Database.Migrate()).
/// Only what is not in the database yet is added, so running it again never creates duplicates.
/// </summary>
public static class SeedData
{
    /// <summary>Used by the dotnet-ef tool, which seeds synchronously.</summary>
    public static void Seed(DbContext context, DemoUserSettings? demoUsers)
    {
        var dbContext = (AppDbContext)context;

        var existingRunCodes = dbContext.AllocationRuns.Select(run => run.RunCode).ToList();
        var existingRoles = dbContext.Roles.Select(role => role.Name!).ToList();
        var existingEmails = dbContext.Users.Select(user => user.NormalizedEmail!).ToList();

        AddMissingRuns(dbContext, existingRunCodes);
        AddMissingRolesAndUsers(dbContext, existingRoles, existingEmails, demoUsers);
        dbContext.SaveChanges();
    }

    /// <summary>Used when the application applies migrations at runtime.</summary>
    public static async Task SeedAsync(DbContext context, DemoUserSettings? demoUsers, CancellationToken cancellationToken)
    {
        var dbContext = (AppDbContext)context;

        var existingRunCodes = await dbContext.AllocationRuns.Select(run => run.RunCode).ToListAsync(cancellationToken);
        var existingRoles = await dbContext.Roles.Select(role => role.Name!).ToListAsync(cancellationToken);
        var existingEmails = await dbContext.Users.Select(user => user.NormalizedEmail!).ToListAsync(cancellationToken);

        AddMissingRuns(dbContext, existingRunCodes);
        AddMissingRolesAndUsers(dbContext, existingRoles, existingEmails, demoUsers);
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

    private static void AddMissingRolesAndUsers(
        AppDbContext dbContext,
        List<string> existingRoles,
        List<string> existingEmails,
        DemoUserSettings? demoUsers)
    {
        // Identity looks names and emails up by their normalized (upper-case) form, so store that form too.
        var normalizer = new UpperInvariantLookupNormalizer();

        var adminRole = new IdentityRole(Roles.Admin) { NormalizedName = normalizer.NormalizeName(Roles.Admin) };
        var viewerRole = new IdentityRole(Roles.Viewer) { NormalizedName = normalizer.NormalizeName(Roles.Viewer) };

        if (!existingRoles.Contains(Roles.Admin))
        {
            dbContext.Roles.Add(adminRole);
        }

        if (!existingRoles.Contains(Roles.Viewer))
        {
            dbContext.Roles.Add(viewerRole);
        }

        // No demo settings (any environment other than Development): roles only, no accounts with known passwords.
        if (demoUsers is null)
        {
            return;
        }

        AddDemoUser(dbContext, normalizer, existingEmails, demoUsers.AdminEmail, demoUsers.AdminPassword, Roles.Admin);
        AddDemoUser(dbContext, normalizer, existingEmails, demoUsers.ViewerEmail, demoUsers.ViewerPassword, Roles.Viewer);
    }

    private static void AddDemoUser(
        AppDbContext dbContext,
        UpperInvariantLookupNormalizer normalizer,
        List<string> existingEmails,
        string email,
        string password,
        string roleName)
    {
        var normalizedEmail = normalizer.NormalizeEmail(email);
        if (string.IsNullOrWhiteSpace(email) || existingEmails.Contains(normalizedEmail))
        {
            return;
        }

        var user = new IdentityUser
        {
            UserName = email,
            NormalizedUserName = normalizedEmail,
            Email = email,
            NormalizedEmail = normalizedEmail,
            EmailConfirmed = true,
            // UserManager.CreateAsync would switch this on; we build the user directly, so set it here,
            // otherwise the "lock after 5 wrong passwords" rule would not apply to the demo users.
            LockoutEnabled = true,
            SecurityStamp = Guid.NewGuid().ToString(),
        };

        // Identity's own hasher, so the database never holds the plain-text password.
        user.PasswordHash = new PasswordHasher<IdentityUser>().HashPassword(user, password);
        dbContext.Users.Add(user);

        // The role may have been added in this same run (not saved yet), so look in the tracked entities first.
        var normalizedRoleName = normalizer.NormalizeName(roleName);
        var role = dbContext.Roles.Local.FirstOrDefault(r => r.NormalizedName == normalizedRoleName)
            ?? dbContext.Roles.First(r => r.NormalizedName == normalizedRoleName);

        dbContext.UserRoles.Add(new IdentityUserRole<string> { UserId = user.Id, RoleId = role.Id });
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
