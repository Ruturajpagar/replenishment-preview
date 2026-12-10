using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Replenishment.Application.Auth;
using Replenishment.Application.Common;
using Replenishment.Application.Runs;

namespace Replenishment.Api.Controllers;

/// <summary>Run history and run review. Admin only: a Viewer gets 403, a signed-out caller 401.</summary>
[ApiController]
[Route("api/runs")]
[Authorize(Roles = Roles.Admin)]
public class RunsController : ControllerBase
{
    private readonly IRunService _runService;

    public RunsController(IRunService runService)
    {
        _runService = runService;
    }

    /// <summary>GET /api/runs?page=1&amp;pageSize=10 — newest first. 400 when page or pageSize is out of range.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<RunSummary>>> GetHistory(
        int page = 1,
        int pageSize = PagingRules.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        if (page < 1)
        {
            ModelState.AddModelError(nameof(page), "Page must be 1 or more.");
        }

        if (pageSize < 1 || pageSize > PagingRules.MaxPageSize)
        {
            ModelState.AddModelError(nameof(pageSize), $"Page size must be between 1 and {PagingRules.MaxPageSize}.");
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        return await _runService.GetHistoryAsync(page, pageSize, cancellationToken);
    }

    /// <summary>GET /api/runs/R-102?exceptionsOnly=true — 404 when the run does not exist.</summary>
    [HttpGet("{runCode}")]
    public async Task<ActionResult<RunReview>> GetReview(
        string runCode,
        bool exceptionsOnly = false,
        CancellationToken cancellationToken = default)
    {
        var review = await _runService.GetReviewAsync(runCode, exceptionsOnly, cancellationToken);
        if (review is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: $"Run '{runCode}' was not found.");
        }

        return review;
    }
}
