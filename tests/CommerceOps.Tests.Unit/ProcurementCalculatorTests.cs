using CommerceOps.Application.Abstractions;
using CommerceOps.Application.Procurement;

namespace CommerceOps.Tests.Unit;

public sealed class ProcurementCalculatorTests
{
    [Fact]
    public void Calculate_orders_by_nearest_stockout()
    {
        var createdAt = new DateTimeOffset(2026, 6, 21, 10, 0, 0, TimeSpan.Zero);
        var signals = new[]
        {
            new InventorySignal(1, "SKU-200", "Bottle", 200, 50, 5m, 5, 10m),
            new InventorySignal(2, "SKU-100", "Backpack", 12, 20, 6m, 7, 30m),
            new InventorySignal(3, "SKU-300", "Sleeve", 25, 10, 1m, 4, 12m)
        };

        var result = ProcurementCalculator.Calculate(signals, createdAt);

        Assert.Single(result);
        Assert.Equal("SKU-100", result[0].Sku);
        Assert.Equal(114, result[0].RecommendedOrderQuantity);
        Assert.Equal(2m, result[0].EstimatedStockoutDays);
    }

    [Fact]
    public void Calculate_reorders_static_inventory_when_below_reorder_point()
    {
        var createdAt = new DateTimeOffset(2026, 6, 21, 10, 0, 0, TimeSpan.Zero);
        var signals = new[]
        {
            new InventorySignal(1, "SKU-100", "Backpack", 9, 10, 0m, 7, 30m)
        };

        var result = ProcurementCalculator.Calculate(signals, createdAt);

        Assert.Single(result);
        Assert.Equal(1, result[0].RecommendedOrderQuantity);
        Assert.Equal(999m, result[0].EstimatedStockoutDays);
    }
}
