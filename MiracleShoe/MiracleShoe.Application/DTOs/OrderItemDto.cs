namespace MiracleShoe.Application.DTOs;

public class OrderItemDto
{
    public int OrderItemId { get; set; }
    public int StockItemId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ManufacturerName { get; set; } = string.Empty;
    public decimal SizeValue { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal => Quantity * UnitPrice;
}