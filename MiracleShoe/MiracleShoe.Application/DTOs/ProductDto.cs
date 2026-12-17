namespace MiracleShoe.Application.DTOs;

public class ProductDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string ManufacturerName { get; set; } = string.Empty;
    public string? ImagePath { get; set; }
    public string? Description { get; set; }
    public string? Composition { get; set; }
    public decimal BasePrice { get; set; }
    public decimal DiscountedPrice { get; set; }
    public bool HasDiscount { get; set; }
    public int TotalQuantity { get; set; }
    public string QuantityLabel => TotalQuantity > 5 ? "много" : "мало";
    public bool IsLowStock => TotalQuantity <= 3;
    public List<StockItemDto> StockItems { get; set; } = [];
}
