using Microsoft.Extensions.Logging;
using Replenishment.Domain.Preview;

namespace Replenishment.Application.Preview;

public class PreviewService : IPreviewService
{
    private readonly ILogger<PreviewService> _logger;

    public PreviewService(ILogger<PreviewService> logger)
    {
        _logger = logger;
    }

    public PreviewOutcome Preview(int remainingShortfall, List<SkuQuantity> earlierAllocations, List<SkuQuantity> warehouseStock)
    {
        var errors = PreviewValidator.Validate(remainingShortfall, earlierAllocations, warehouseStock);
        if (errors.Count > 0)
        {
            // Only the count and the field names are logged, never the submitted SKUs or quantities.
            _logger.LogInformation(
                "Preview rejected with {ErrorCount} validation errors on {Fields}.",
                errors.Count,
                errors.Select(error => error.Field).Distinct().ToList());

            return new PreviewOutcome { Errors = errors };
        }

        var result = PreviewCalculator.Calculate(remainingShortfall, earlierAllocations, warehouseStock);

        _logger.LogInformation(
            "Preview calculated: {NewUnits} new units across {SkuCount} SKUs, {UnitsStillNeeded} still needed, stop reason {StopReason}.",
            result.TotalNewUnits,
            result.NewAllocations.Count,
            result.UnitsStillNeeded,
            result.StopReason?.ToString() ?? "none");

        return new PreviewOutcome { Result = result };
    }
}
