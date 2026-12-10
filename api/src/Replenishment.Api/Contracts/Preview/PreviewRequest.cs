using System.ComponentModel.DataAnnotations;

namespace Replenishment.Api.Contracts.Preview;

/// <summary>
/// POST /api/preview body. The [Required] checks cover missing fields; the business checks
/// (negative values, duplicate SKUs, earlier quantity above 2) are done by the domain PreviewValidator.
/// </summary>
public class PreviewRequest
{
    [Required]
    public int? RemainingShortfall { get; set; }

    /// <summary>Units already allocated to the store per SKU. Send [] when there are none.</summary>
    [Required]
    public List<SkuQuantityRequest>? EarlierAllocations { get; set; }

    /// <summary>Warehouse SKUs with available units, highest priority first.</summary>
    [Required]
    public List<SkuQuantityRequest>? WarehouseStock { get; set; }
}
