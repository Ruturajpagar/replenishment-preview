namespace Replenishment.Infrastructure.Persistence.Seeding;

/// <summary>
/// Demo sign-in accounts, read from the "DemoUsers" configuration section.
/// Only appsettings.Development.json has this section, so other environments never get accounts with known passwords.
/// </summary>
public class DemoUserSettings
{
    public string AdminEmail { get; set; } = string.Empty;

    public string AdminPassword { get; set; } = string.Empty;

    public string ViewerEmail { get; set; } = string.Empty;

    public string ViewerPassword { get; set; } = string.Empty;
}
