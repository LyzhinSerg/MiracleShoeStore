using MiracleShoe.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace MiracleShoe.Application.Services;

public class OrderItemService(DatabaseContext context)
{
    public async Task RemoveItemAsync(int orderItemId)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();

        var item = await context.OrderItems
            .Include(oi => oi.StockItem)
            .FirstOrDefaultAsync(oi => oi.OrderItemId == orderItemId)
            ?? throw new InvalidOperationException("Позиция заказа не найдена.");

        item.StockItem.Quantity += item.Quantity;
        context.OrderItems.Remove(item);

        await context.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
