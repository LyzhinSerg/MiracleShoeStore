namespace MiracleShoe.Domain.Models;

public class Size
{
    public int SizeId { get; set; }
    public decimal SizeValue { get; set; }
    public ICollection<StockItem> StockItems { get; set; } = [];
}