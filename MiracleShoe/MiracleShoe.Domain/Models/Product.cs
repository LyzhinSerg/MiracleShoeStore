namespace MiracleShoe.Domain.Models;

public class Product
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public int SubcategoryId { get; set; }
    public Subcategory Subcategory { get; set; } = null!;
    public int ManufacturerId { get; set; }
    public Manufacturer Manufacturer { get; set; } = null!;
    public string? ImagePath { get; set; }
    public string? Description { get; set; }
    public string? Composition { get; set; }
    public decimal Price { get; set; }
    public ICollection<StockItem> StockItems { get; set; } = [];
}