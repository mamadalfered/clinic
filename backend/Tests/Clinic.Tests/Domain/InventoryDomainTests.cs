using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Exceptions;

namespace Clinic.Tests.Domain;

/// <summary>رفتار دامنهٔ موجودی انبار (قفل رگرسیون).</summary>
public sealed class InventoryDomainTests
{
    private static readonly DateTime Now = new(2026, 12, 15, 8, 0, 0, DateTimeKind.Utc);

    private static InventoryItem New(decimal qty = 10, decimal reorder = 5) =>
        InventoryItem.Create("استامینوفن", InventoryCategories.Medicine, "قرص", qty, reorder, null, Now);

    [Fact]
    public void Create_valid_item()
    {
        var item = New();
        Assert.Equal(10m, item.Quantity);
        Assert.False(item.IsLow);
    }

    [Fact]
    public void Create_rejects_negative_quantity() =>
        Assert.Throws<AppValidationException>(() => New(-1));

    [Fact]
    public void Stock_out_beyond_available_is_rejected()
    {
        var item = New(3, 1);
        Assert.Throws<AppValidationException>(() => item.StockOut(5, Now));
    }

    [Fact]
    public void Stock_in_and_out_update_quantity()
    {
        var item = New(10, 5);
        item.StockOut(4, Now);
        Assert.Equal(6m, item.Quantity);
        item.StockIn(1, Now);
        Assert.Equal(7m, item.Quantity);
    }

    [Fact]
    public void IsLow_when_at_or_below_reorder_level()
    {
        var item = New(10, 5);
        item.StockOut(5, Now); // quantity == 5, reorder == 5 → low
        Assert.True(item.IsLow);
    }

    [Fact]
    public void Invalid_category_falls_back_to_other()
    {
        var item = InventoryItem.Create("چسب زخم", "unknown", "عدد", 20, 5, null, Now);
        Assert.Equal(InventoryCategories.Other, item.Category);
    }
}
