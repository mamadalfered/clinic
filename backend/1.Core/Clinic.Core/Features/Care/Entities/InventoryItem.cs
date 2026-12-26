using Clinic.Core.Common;
using Clinic.Core.Exceptions;

namespace Clinic.Core.Features.Care.Entities;

/// <summary>دسته‌بندی اقلام موجودی.</summary>
public static class InventoryCategories
{
    public const string Medicine = "medicine";
    public const string Consumable = "consumable";
    public const string Equipment = "equipment";
    public const string Other = "other";

    public static bool IsValid(string? category) =>
        category is Medicine or Consumable or Equipment or Other;
}

/// <summary>
/// قلم موجودی (دارو/مواد مصرفی/تجهیزات). quantity هیچ‌گاه منفی نمی‌شود و
/// هنگام رسیدن به reorderLevel یا پایین‌تر، «کمبود» تلقی می‌شود.
/// </summary>
public sealed class InventoryItem : BaseEntity
{
    public const int NameMaxLength = 150;
    public const int UnitMaxLength = 30;

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = string.Empty;
    public string Category { get; private set; } = InventoryCategories.Medicine;
    public string Unit { get; private set; } = string.Empty;
    public decimal Quantity { get; private set; }
    public decimal ReorderLevel { get; private set; }
    public bool IsActive { get; private set; } = true;
    public string? Note { get; private set; }

    public bool IsLow => Quantity <= ReorderLevel;

    private InventoryItem() { } // EF

    public static InventoryItem Create(string name, string category, string unit, decimal quantity,
        decimal reorderLevel, string? note, DateTime nowUtc)
    {
        Validate(name, unit, quantity, reorderLevel);
        return new InventoryItem
        {
            Name = name.Trim(),
            Category = InventoryCategories.IsValid(category) ? category : InventoryCategories.Other,
            Unit = unit.Trim(),
            Quantity = quantity,
            ReorderLevel = reorderLevel,
            IsActive = true,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            CreatedAt = nowUtc,
        };
    }

    public void Update(string name, string category, string unit, decimal reorderLevel, bool isActive,
        string? note, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > NameMaxLength)
            throw new AppValidationException("نام قلم نامعتبر است.");
        if (reorderLevel < 0)
            throw new AppValidationException("حد سفارش نمی‌تواند منفی باشد.");

        Name = name.Trim();
        Category = InventoryCategories.IsValid(category) ? category : Category;
        Unit = string.IsNullOrWhiteSpace(unit) ? Unit : unit.Trim();
        ReorderLevel = reorderLevel;
        IsActive = isActive;
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        UpdatedAt = nowUtc;
    }

    public void StockIn(decimal amount, DateTime nowUtc)
    {
        if (amount <= 0)
            throw new AppValidationException("مقدار ورود باید مثبت باشد.");
        Quantity += amount;
        UpdatedAt = nowUtc;
    }

    public void StockOut(decimal amount, DateTime nowUtc)
    {
        if (amount <= 0)
            throw new AppValidationException("مقدار خروج باید مثبت باشد.");
        if (amount > Quantity)
            throw new AppValidationException("موجودی کافی نیست.");
        Quantity -= amount;
        UpdatedAt = nowUtc;
    }

    private static void Validate(string name, string unit, decimal quantity, decimal reorderLevel)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > NameMaxLength)
            throw new AppValidationException("نام قلم نامعتبر است.");
        if (string.IsNullOrWhiteSpace(unit) || unit.Trim().Length > UnitMaxLength)
            throw new AppValidationException("واحد نامعتبر است.");
        if (quantity < 0)
            throw new AppValidationException("مقدار موجودی نمی‌تواند منفی باشد.");
        if (reorderLevel < 0)
            throw new AppValidationException("حد سفارش نمی‌تواند منفی باشد.");
    }
}
