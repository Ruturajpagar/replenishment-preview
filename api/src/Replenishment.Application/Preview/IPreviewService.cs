using Replenishment.Domain.Preview;

namespace Replenishment.Application.Preview;

public interface IPreviewService
{
    /// <summary>Validates the request, then calculates the preview. Saves nothing and changes no stock.</summary>
    PreviewOutcome Preview(int remainingShortfall, List<SkuQuantity> earlierAllocations, List<SkuQuantity> warehouseStock);
}
