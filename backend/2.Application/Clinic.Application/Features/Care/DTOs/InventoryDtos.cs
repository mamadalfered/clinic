namespace Clinic.Application.Features.Care.DTOs;

public sealed class InventoryItemDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal ReorderLevel { get; set; }
    public bool IsLow { get; set; }
    public bool IsActive { get; set; }
    public string? Note { get; set; }
}

public sealed class InventoryItemRequest
{
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = "medicine";
    public string Unit { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal ReorderLevel { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Note { get; set; }
}

public sealed class AdjustStockRequest
{
    /// <summary>in | out</summary>
    public string Direction { get; set; } = "in";
    public decimal Amount { get; set; }
}
