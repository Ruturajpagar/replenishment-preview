namespace Replenishment.Domain.Preview;

/// <summary>One problem with a preview request, tied to the field it belongs to (e.g. "warehouseStock[1].sku").</summary>
public class PreviewValidationError
{
    public string Field { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;
}
