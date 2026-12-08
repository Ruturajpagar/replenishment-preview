using Replenishment.Domain.Preview;

namespace Replenishment.Domain.Tests.Preview;

public class PreviewValidatorTests
{
    [Fact]
    public void Valid_request_has_no_errors()
    {
        var errors = PreviewValidator.Validate(3, [Sku("A", 2), Sku("Z", 1)], [Sku("A", 5), Sku("B", 0)]);

        Assert.Empty(errors);
    }

    [Fact]
    public void Empty_lists_and_zero_shortfall_are_valid()
    {
        var errors = PreviewValidator.Validate(0, [], []);

        Assert.Empty(errors);
    }

    [Fact]
    public void Negative_shortfall_is_rejected()
    {
        var errors = PreviewValidator.Validate(-1, [], [Sku("A", 3)]);

        AssertSingleError(errors, "remainingShortfall");
    }

    [Fact]
    public void Missing_lists_are_rejected()
    {
        var errors = PreviewValidator.Validate(1, null, null);

        Assert.Equal(["earlierAllocations", "warehouseStock"], errors.Select(e => e.Field));
    }

    [Fact]
    public void Missing_entry_is_rejected()
    {
        var errors = PreviewValidator.Validate(1, [], [Sku("A", 3), null!]);

        AssertSingleError(errors, "warehouseStock[1]");
    }

    [Fact]
    public void Blank_sku_is_rejected()
    {
        var errors = PreviewValidator.Validate(1, [], [Sku("A", 3), Sku(" ", 3)]);

        AssertSingleError(errors, "warehouseStock[1].sku");
    }

    [Fact]
    public void Negative_warehouse_units_are_rejected()
    {
        var errors = PreviewValidator.Validate(1, [], [Sku("A", -1)]);

        AssertSingleError(errors, "warehouseStock[0].units");
    }

    [Fact]
    public void Negative_earlier_units_are_rejected()
    {
        var errors = PreviewValidator.Validate(1, [Sku("A", -1)], []);

        AssertSingleError(errors, "earlierAllocations[0].units");
    }

    [Fact]
    public void Duplicate_warehouse_sku_is_rejected_without_regard_to_case()
    {
        // "a" is the same SKU as "A", so the second entry is a duplicate.
        var errors = PreviewValidator.Validate(1, [], [Sku("A", 3), Sku("B", 3), Sku("a", 3)]);

        AssertSingleError(errors, "warehouseStock[2].sku");
    }

    [Fact]
    public void Duplicate_earlier_sku_is_rejected()
    {
        var errors = PreviewValidator.Validate(1, [Sku("A", 1), Sku("A", 1)], []);

        AssertSingleError(errors, "earlierAllocations[1].sku");
    }

    [Fact]
    public void Same_sku_in_both_lists_is_allowed()
    {
        // The duplicate rule is per list: a SKU already at the store can also be in the warehouse.
        var errors = PreviewValidator.Validate(1, [Sku("A", 1)], [Sku("A", 3)]);

        Assert.Empty(errors);
    }

    [Fact]
    public void Earlier_quantity_above_two_is_rejected()
    {
        var errors = PreviewValidator.Validate(1, [Sku("A", 3)], []);

        AssertSingleError(errors, "earlierAllocations[0].units");
    }

    [Fact]
    public void Warehouse_stock_above_two_is_allowed()
    {
        // The two-unit limit is for the store, not the warehouse.
        var errors = PreviewValidator.Validate(1, [], [Sku("A", 50)]);

        Assert.Empty(errors);
    }

    [Fact]
    public void All_problems_are_reported_together()
    {
        var errors = PreviewValidator.Validate(-1, [Sku("A", 3)], [Sku("", -2)]);

        Assert.Equal(
            ["remainingShortfall", "earlierAllocations[0].units", "warehouseStock[0].sku", "warehouseStock[0].units"],
            errors.Select(e => e.Field));
    }

    private static SkuQuantity Sku(string sku, int units) => new() { Sku = sku, Units = units };

    private static void AssertSingleError(List<PreviewValidationError> errors, string expectedField)
    {
        var error = Assert.Single(errors);
        Assert.Equal(expectedField, error.Field);
        Assert.False(string.IsNullOrWhiteSpace(error.Message));
    }
}
