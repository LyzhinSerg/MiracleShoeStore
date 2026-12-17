namespace MiracleShoe.Domain.Models;

public class Manufacturer
{
    public int ManufacturerId { get; set; }
    public string ManufacturerName { get; set; } = string.Empty;
    public ICollection<Product> Products { get; set; } = [];
}