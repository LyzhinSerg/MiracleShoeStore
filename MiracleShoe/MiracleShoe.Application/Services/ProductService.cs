using MiracleShoe.Application.DTOs;
using MiracleShoe.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace MiracleShoe.Application.Services;

public class ProductService(DatabaseContext context)
{
    private const decimal DiscountRate = 0.25m;

    public async Task<List<ProductDto>> GetCatalogAsync(string? search = null, string? category = null, string? sort = null)
    {
        DateTime today = DateTime.Today;
        DateTime currentMonthStart = new(today.Year, today.Month, 1);
        DateTime previousMonthStart = currentMonthStart.AddMonths(-1);

        List<int> orderedPrevMonthIds = await context.OrderItems
            .Where(oi => oi.Order.OrderDate >= previousMonthStart && oi.Order.OrderDate < currentMonthStart)
            .Select(oi => oi.StockItem.ProductId)
            .Distinct()
            .ToListAsync();

        HashSet<int> orderedSet = new(orderedPrevMonthIds);

        var products = await context.Products
            .Include(p => p.Category)
            .Include(p => p.Manufacturer)
            .Include(p => p.StockItems)
                .ThenInclude(s => s.Size)
            .ToListAsync();

        IEnumerable<ProductDto> dtos = products.Select(p =>
        {
            bool hasDiscount = !orderedSet.Contains(p.ProductId);
            decimal finalPrice = hasDiscount
                ? Math.Round(p.Price * (1m - DiscountRate), 2, MidpointRounding.AwayFromZero)
                : p.Price;

            return new ProductDto
            {
                ProductId = p.ProductId,
                ProductName = p.ProductName,
                CategoryName = p.Category.CategoryName,
                ManufacturerName = p.Manufacturer.ManufacturerName,
                ImagePath = p.ImagePath,
                Description = p.Description,
                Composition = p.Composition,
                BasePrice = p.Price,
                DiscountedPrice = finalPrice,
                HasDiscount = hasDiscount,
                TotalQuantity = p.StockItems.Sum(s => s.Quantity),
                StockItems = p.StockItems
                    .OrderBy(s => s.Size.SizeValue)
                    .Select(s => new StockItemDto
                    {
                        StockItemId = s.StockItemId,
                        SizeId = s.SizeId,
                        SizeValue = s.Size.SizeValue,
                        Quantity = s.Quantity
                    })
                    .ToList()
            };
        });

        if (!string.IsNullOrWhiteSpace(search))
        {
            string query = search.Trim();
            dtos = dtos.Where(p =>
                p.ProductName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                (p.Description != null && p.Description.Contains(query, StringComparison.OrdinalIgnoreCase)));
        }

        if (!string.IsNullOrWhiteSpace(category) && category != "Все категории")
        {
            dtos = dtos.Where(p => p.CategoryName == category);
        }

        dtos = sort switch
        {
            "price_asc" => dtos.OrderBy(p => p.DiscountedPrice),
            "price_desc" => dtos.OrderByDescending(p => p.DiscountedPrice),
            _ => dtos
        };

        return dtos.ToList();
    }

    public async Task<ProductDto?> GetByIdAsync(int productId)
    {
        List<ProductDto> all = await GetCatalogAsync();
        return all.FirstOrDefault(p => p.ProductId == productId);
    }
}
