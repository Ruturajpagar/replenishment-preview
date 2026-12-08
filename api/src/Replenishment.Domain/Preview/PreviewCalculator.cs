namespace Replenishment.Domain.Preview;

/// <summary>
/// Works out which warehouse SKUs to send to one store and brand to fill a shortfall.
/// It only calculates: nothing is saved and no stock is changed.
/// </summary>
public static class PreviewCalculator
{
    /// <summary>A store may hold at most this many units of one SKU.</summary>
    public const int MaxUnitsPerSku = 2;

    /// <summary>Distinct SKUs must be at least this percentage of the store's total units.</summary>
    public const int MinBreadthPercent = 85;

    /// <param name="remainingShortfall">Units the store still needs.</param>
    /// <param name="earlierAllocations">Units already allocated to the store, per SKU (may include SKUs not in the warehouse list).</param>
    /// <param name="warehouseStock">Warehouse SKUs with available units, highest priority first.</param>
    public static PreviewResult Calculate(
        int remainingShortfall,
        IEnumerable<SkuQuantity> earlierAllocations,
        IEnumerable<SkuQuantity> warehouseStock)
    {
        // Units allocated to the store per SKU so far. SKU codes are compared without regard to case.
        var allocatedPerSku = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var earlier in earlierAllocations)
        {
            allocatedPerSku[earlier.Sku] = earlier.Units;
        }

        // Working copy of the ranked warehouse list, so the caller's data is never changed.
        var stockList = warehouseStock.ToList();
        var skus = stockList.Select(stock => stock.Sku).ToList();
        var availableUnits = stockList.Select(stock => stock.Units).ToList();

        // New units per SKU, plus the order in which SKUs were first chosen.
        var newUnitsPerSku = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var chosenOrder = new List<string>();

        var shortfall = remainingShortfall;
        PreviewStopReason? stopReason = null;

        while (shortfall > 0)
        {
            var index = ChooseNextSku(skus, availableUnits, allocatedPerSku);
            if (index < 0)
            {
                stopReason = PreviewStopReason.NoEligibleSku;
                break;
            }

            var sku = skus[index];
            var alreadyAllocated = allocatedPerSku.GetValueOrDefault(sku);

            // Capped by what is still needed, what the warehouse has and the two-unit SKU allowance.
            var quantity = Math.Min(shortfall, Math.Min(availableUnits[index], MaxUnitsPerSku - alreadyAllocated));

            // Breadth rule: reduce the quantity until the store keeps enough distinct SKUs.
            while (quantity > 0 && !KeepsBreadth(allocatedPerSku, sku, quantity))
            {
                quantity--;
            }

            if (quantity == 0)
            {
                stopReason = PreviewStopReason.BreadthLimit;
                break;
            }

            availableUnits[index] -= quantity;
            shortfall -= quantity;
            allocatedPerSku[sku] = alreadyAllocated + quantity;

            if (!newUnitsPerSku.ContainsKey(sku))
            {
                newUnitsPerSku[sku] = 0;
                chosenOrder.Add(sku);
            }
            newUnitsPerSku[sku] += quantity;
        }

        return new PreviewResult
        {
            NewAllocations = chosenOrder
                .Select(sku => new SkuQuantity { Sku = sku, Units = newUnitsPerSku[sku] })
                .ToList(),
            TotalNewUnits = remainingShortfall - shortfall,
            UnitsStillNeeded = shortfall,
            StopReason = stopReason,
        };
    }

    /// <summary>
    /// True when the store would still have distinct SKUs / total units of at least 85% after adding
    /// <paramref name="quantity"/> units of <paramref name="sku"/>. Counts earlier allocations (including SKUs
    /// outside the warehouse list), units accepted during this preview and the proposed units.
    /// </summary>
    private static bool KeepsBreadth(Dictionary<string, int> allocatedPerSku, string sku, int quantity)
    {
        var distinctSkus = allocatedPerSku.Count(entry => entry.Value > 0);
        if (allocatedPerSku.GetValueOrDefault(sku) == 0)
        {
            distinctSkus++; // the proposed SKU is new to the store
        }

        var totalUnits = allocatedPerSku.Values.Sum() + quantity;

        // distinct / total >= 85 / 100, compared in whole numbers so there is no rounding (exactly 85% passes).
        return distinctSkus * 100 >= MinBreadthPercent * totalUnits;
    }

    /// <summary>
    /// Returns the index of the next SKU to allocate, or -1 when none is eligible.
    /// Eligible: the warehouse has units and fewer than two units are allocated to the store.
    /// First pass: highest-ranked eligible SKU with nothing allocated yet. Second pass: highest-ranked eligible repeat.
    /// </summary>
    private static int ChooseNextSku(List<string> skus, List<int> availableUnits, Dictionary<string, int> allocatedPerSku)
    {
        for (var i = 0; i < skus.Count; i++)
        {
            if (availableUnits[i] > 0 && allocatedPerSku.GetValueOrDefault(skus[i]) == 0)
            {
                return i;
            }
        }

        for (var i = 0; i < skus.Count; i++)
        {
            if (availableUnits[i] > 0 && allocatedPerSku.GetValueOrDefault(skus[i]) < MaxUnitsPerSku)
            {
                return i;
            }
        }

        return -1;
    }
}
