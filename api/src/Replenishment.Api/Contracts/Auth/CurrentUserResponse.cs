namespace Replenishment.Api.Contracts.Auth;

/// <summary>Who is signed in. The UI uses Roles to show or hide the Admin-only pages.</summary>
public class CurrentUserResponse
{
    public string Email { get; set; } = string.Empty;

    public List<string> Roles { get; set; } = [];
}
