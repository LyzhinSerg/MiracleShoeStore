using MiracleShoe.Application.DTOs;
using MiracleShoe.DataAccess;
using MiracleShoe.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace MiracleShoe.Application.Services;

public class OrderService(DatabaseContext context, ProductService productService)
{
    public async Task<List<OrderDto>> GetAllAsync()
    {
        var orders = await context.Orders
            .Include(o => o.User)
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.StockItem)
                    .ThenInclude(s => s.Product)
                        .ThenInclude(p => p.Manufacturer)
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.StockItem)
                    .ThenInclude(s => s.Size)
            .OrderByDescending(o => o.OrderDate)
            .ThenByDescending(o => o.OrderId)
            .ToListAsync();

        return orders.Select(MapOrder).ToList();
    }

    public async Task<int> CreateOrderAsync(CreateOrderDto request)
    {
        if (request.Items.Count == 0)
        {
            throw new InvalidOperationException("Заказ должен содержать хотя бы одну товарную позицию.");
        }

        List<ProductDto> catalog = await productService.GetCatalogAsync();
        Dictionary<int, decimal> priceByProductId = catalog.ToDictionary(p => p.ProductId, p => p.DiscountedPrice);

        await using var transaction = await context.Database.BeginTransactionAsync();

        Order order = new()
        {
            OrderDate = DateTime.Today,
            UserId = request.UserId
        };

        context.Orders.Add(order);
        await context.SaveChangesAsync();

        foreach (CreateOrderItemDto item in request.Items)
        {
            if (item.Quantity <= 0)
            {
                throw new InvalidOperationException("Количество пар должно быть положительным числом.");
            }

            StockItem stock = await context.StockItems
                .Include(s => s.Product)
                .Include(s => s.Size)
                .FirstOrDefaultAsync(s => s.StockItemId == item.StockItemId)
                ?? throw new InvalidOperationException("Выбранная товарная позиция не найдена.");

            if (stock.Quantity < item.Quantity)
            {
                throw new InvalidOperationException(
                    $"Недостаточно товара «{stock.Product.ProductName}» (размер {stock.Size.SizeValue}). Доступно: {stock.Quantity}.");
            }

            stock.Quantity -= item.Quantity;

            decimal unitPrice = priceByProductId.TryGetValue(stock.ProductId, out decimal discounted)
                ? discounted
                : stock.Product.Price;

            OrderItem orderItem = new()
            {
                OrderId = order.OrderId,
                StockItemId = stock.StockItemId,
                Quantity = item.Quantity,
                UnitPrice = unitPrice
            };

            context.OrderItems.Add(orderItem);
        }

        await context.SaveChangesAsync();
        await transaction.CommitAsync();
        return order.OrderId;
    }

    public async Task UpdateOrderDateAsync(int orderId, DateTime newDate)
    {
        Order order = await context.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId)
            ?? throw new InvalidOperationException("Заказ не найден.");

        order.OrderDate = newDate.Date;
        await context.SaveChangesAsync();
    }

    public async Task DeleteOrderAsync(int orderId)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();

        Order order = await context.Orders
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.StockItem)
            .FirstOrDefaultAsync(o => o.OrderId == orderId)
            ?? throw new InvalidOperationException("Заказ не найден.");

        foreach (OrderItem item in order.OrderItems)
        {
            item.StockItem.Quantity += item.Quantity;
        }

        context.Orders.Remove(order);
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static OrderDto MapOrder(Order o)
    {
        List<OrderItemDto> items = o.OrderItems.Select(oi => new OrderItemDto
        {
            OrderItemId = oi.OrderItemId,
            StockItemId = oi.StockItemId,
            ProductName = oi.StockItem.Product.ProductName,
            ManufacturerName = oi.StockItem.Product.Manufacturer.ManufacturerName,
            SizeValue = oi.StockItem.Size.SizeValue,
            Quantity = oi.Quantity,
            UnitPrice = oi.UnitPrice
        }).ToList();

        return new OrderDto
        {
            OrderId = o.OrderId,
            OrderDate = o.OrderDate,
            UserId = o.UserId,
            ClientFullName = o.User.FullName,
            TotalAmount = items.Sum(i => i.LineTotal),
            Items = items
        };
    }
}
