using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Replenishment.Api.Contracts.Preview;
using Replenishment.Application.Auth;
using Replenishment.Application.Preview;
using Replenishment.Domain.Preview;

namespace Replenishment.Api.Controllers;

/// <summary>Replenishment preview for one gap. Admin only. Calculates only: nothing is saved and no stock changes.</summary>
[ApiController]
[Route("api/preview")]
[Authorize(Roles = Roles.Admin)]
public class PreviewController : ControllerBase
{
    private readonly IPreviewService _previewService;

    public PreviewController(IPreviewService previewService)
    {
        _previewService = previewService;
    }

    [HttpPost]
    public ActionResult<PreviewResult> Preview(PreviewRequest request)
    {
        // [ApiController] has already returned 400 for missing fields and non-integer quantities,
        // so the values below are present.
        var outcome = _previewService.Preview(
            request.RemainingShortfall!.Value,
            ToDomain(request.EarlierAllocations!),
            ToDomain(request.WarehouseStock!));

        if (!outcome.IsValid)
        {
            foreach (var error in outcome.Errors)
            {
                ModelState.AddModelError(error.Field, error.Message);
            }

            return ValidationProblem(ModelState);
        }

        return outcome.Result!;
    }

    private static List<SkuQuantity> ToDomain(List<SkuQuantityRequest> items)
    {
        return items
            .Select(item => new SkuQuantity { Sku = item.Sku ?? string.Empty, Units = item.Units ?? 0 })
            .ToList();
    }
}
