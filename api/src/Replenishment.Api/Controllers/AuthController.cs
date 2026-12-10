using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Replenishment.Api.Contracts.Auth;

namespace Replenishment.Api.Controllers;

/// <summary>
/// Sign-in with ASP.NET Identity. A successful login sets an HttpOnly authentication cookie,
/// which the browser sends with every later request; JavaScript cannot read it.
/// </summary>
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager,
        ILogger<AuthController> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _logger = logger;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<CurrentUserResponse>> Login(LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            // Same answer as a wrong password, so the response does not reveal which emails exist.
            // The email and password are never logged.
            _logger.LogWarning("Sign-in failed: no matching account.");
            return InvalidCredentials();
        }

        // lockoutOnFailure: wrong passwords count towards the lockout configured in Infrastructure.
        var result = await _signInManager.PasswordSignInAsync(user, request.Password, isPersistent: false, lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            _logger.LogWarning("Sign-in refused: user {UserId} is locked out.", user.Id);
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Too many failed attempts. Try again in a few minutes.");
        }

        if (!result.Succeeded)
        {
            _logger.LogWarning("Sign-in failed for user {UserId}.", user.Id);
            return InvalidCredentials();
        }

        _logger.LogInformation("User {UserId} signed in.", user.Id);

        var roles = await _userManager.GetRolesAsync(user);
        return new CurrentUserResponse { Email = user.Email ?? string.Empty, Roles = roles.ToList() };
    }

    /// <summary>Always allowed, so the UI can clear the cookie even when the session has already expired.</summary>
    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return NoContent();
    }

    /// <summary>The signed-in user. Returns 401 when the cookie is missing or expired, which the UI treats as "sign in again".</summary>
    [HttpGet("me")]
    public ActionResult<CurrentUserResponse> Me()
    {
        return new CurrentUserResponse
        {
            Email = User.Identity?.Name ?? string.Empty,
            Roles = User.FindAll(ClaimTypes.Role).Select(claim => claim.Value).ToList(),
        };
    }

    private ObjectResult InvalidCredentials()
    {
        return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid email or password.");
    }
}
