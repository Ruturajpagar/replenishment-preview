using System.ComponentModel.DataAnnotations;

namespace Replenishment.Api.Contracts.Preview;

public class SkuQuantityRequest
{
    [Required]
    public string? Sku { get; set; }

    /// <summary>Nullable so a missing value is reported as "required" instead of silently becoming 0.
    /// A non-integer such as 1.5 cannot be read into an int, so it is rejected with 400 before this point.</summary>
    [Required]
    public int? Units { get; set; }
}
