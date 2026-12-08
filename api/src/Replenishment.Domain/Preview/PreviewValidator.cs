namespace Replenishment.Domain.Preview;

/// <summary>
/// Checks a preview request before it is calculated. Returns every problem found (an empty list means the request is valid),
/// so the API can answer 400 with all the errors at once instead of one at a time.
/// </summary>
public static class PreviewValidator
{
    public static List<PreviewValidationError> Validate(
        int remainingShortfall,
        IReadOnlyList<SkuQuantity>? earlierAllocations,
        IReadOnlyList<SkuQuantity>? warehouseStock)
    {
        var errors = new List<PreviewValidationError>();

        if (remainingShortfall < 0)
        {
            AddError(errors, "remainingShortfall", "Remaining shortfall cannot be negative.");
        }

        // Earlier allocations are units already at the store, so they can never be above the two-unit limit.
        CheckList(errors, "earlierAllocations", earlierAllocations, maxUnits: PreviewCalculator.MaxUnitsPerSku);

        // Warehouse stock can be any non-negative number.
        CheckList(errors, "warehouseStock", warehouseStock, maxUnits: null);

        return errors;
    }

    private static void CheckList(
        List<PreviewValidationError> errors,
        string listName,
        IReadOnlyList<SkuQuantity>? items,
        int? maxUnits)
    {
        if (items is null)
        {
            AddError(errors, listName, "This list is required (send an empty list if there is nothing).");
            return;
        }

        // SKU codes already seen in this list, compared without regard to case ("A" and "a" are the same SKU).
        var seenSkus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var field = $"{listName}[{i}]";

            if (item is null)
            {
                AddError(errors, field, "Entry is required.");
                continue;
            }

            if (string.IsNullOrWhiteSpace(item.Sku))
            {
                AddError(errors, $"{field}.sku", "SKU is required.");
            }
            else if (!seenSkus.Add(item.Sku))
            {
                AddError(errors, $"{field}.sku", $"SKU '{item.Sku}' appears more than once in this list.");
            }

            if (item.Units < 0)
            {
                AddError(errors, $"{field}.units", "Units cannot be negative.");
            }
            else if (maxUnits.HasValue && item.Units > maxUnits.Value)
            {
                AddError(errors, $"{field}.units", $"A store can hold at most {maxUnits.Value} units of one SKU.");
            }
        }
    }

    private static void AddError(List<PreviewValidationError> errors, string field, string message)
    {
        errors.Add(new PreviewValidationError { Field = field, Message = message });
    }
}
