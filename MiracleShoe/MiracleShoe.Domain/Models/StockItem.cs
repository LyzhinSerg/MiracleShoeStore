namespace MiracleShoe.Domain.Models;

public class StockItem
{
    public int StockItemId { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int SizeId { get; set; }
    public Size Size { get; set; } = null!;
    public int Quantity { get; set; }
    public ICollection<OrderItem> OrderItems { get; set; } = [];
}