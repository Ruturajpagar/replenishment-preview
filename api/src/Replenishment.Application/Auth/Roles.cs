namespace Replenishment.Application.Auth;

/// <summary>Role names, shared by the seeder and the [Authorize] attributes so they cannot drift apart.</summary>
public static class Roles
{
    /// <summary>Can use every feature: run history, run review and replenishment preview.</summary>
    public const string Admin = "Admin";

    /// <summary>Can sign in, but is refused (403) by the feature endpoints.</summary>
    public const string Viewer = "Viewer";
}
