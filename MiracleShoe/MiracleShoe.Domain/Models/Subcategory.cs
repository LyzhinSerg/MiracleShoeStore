namespace MiracleShoe.Domain.Models;

public class Subcategory
{
    public int SubcategoryId { get; set; }
    public string SubcategoryName { get; set; } = string.Empty;
    public ICollection<Product> Products { get; set; } = [];
}