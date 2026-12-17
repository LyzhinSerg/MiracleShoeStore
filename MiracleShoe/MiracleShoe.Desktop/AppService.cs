using MiracleShoe.Application.DTOs;
using MiracleShoe.Application.Services;
using MiracleShoe.DataAccess;
using MiracleShoe.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace MiracleShoe.Desktop;

public static class AppService
{
    // Замените Server на имя вашего экземпляра SQL Server (например, .\SQLEXPRESS)
    private const string ConnectionString =
        "Server=localhost;Database=MiracleShoeDb;Trusted_Connection=True;TrustServerCertificate=True;";

    private static DatabaseContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseSqlServer(ConnectionString)
            .Options;

        return new DatabaseContext(options);
    }

    public static async Task<UserDto?> LoginAsync(string login)
    {
        await using var db = CreateContext();
        var userService = new UserService(db);
        return await userService.AuthenticateByLoginAsync(login);
    }

    public static async Task<List<UserDto>> GetUsersAsync()
    {
        await using var db = CreateContext();
        var userService = new UserService(db);
        return await userService.GetAllAsync();
    }

    public static async Task<List<ProductDto>> GetProductsAsync(string? search = null, string? category = null, string? sort = null)
    {
        await using var db = CreateContext();
        var productService = new ProductService(db);
        return await productService.GetCatalogAsync(search, category, sort);
    }

    public static async Task<ProductDto?> GetProductByIdAsync(int productId)
    {
        await using var db = CreateContext();
        var productService = new ProductService(db);
        return await productService.GetByIdAsync(productId);
    }

    public static async Task<List<Category>> GetCategoriesAsync()
    {
        await using var db = CreateContext();
        var categoryService = new CategoryService(db);
        return await categoryService.GetAllAsync();
    }

    public static async Task<List<OrderDto>> GetOrdersAsync()
    {
        await using var db = CreateContext();
        var productService = new ProductService(db);
        var orderService = new OrderService(db, productService);
        return await orderService.GetAllAsync();
    }

    public static async Task<int> CreateOrderAsync(CreateOrderDto request)
    {
        await using var db = CreateContext();
        var productService = new ProductService(db);
        var orderService = new OrderService(db, productService);
        return await orderService.CreateOrderAsync(request);
    }

    public static async Task UpdateOrderDateAsync(int orderId, DateTime newDate)
    {
        await using var db = CreateContext();
        var productService = new ProductService(db);
        var orderService = new OrderService(db, productService);
        await orderService.UpdateOrderDateAsync(orderId, newDate);
    }

    public static async Task DeleteOrderAsync(int orderId)
    {
        await using var db = CreateContext();
        var productService = new ProductService(db);
        var orderService = new OrderService(db, productService);
        await orderService.DeleteOrderAsync(orderId);
    }

    public static async Task DeleteOrderItemAsync(int orderItemId)
    {
        await using var db = CreateContext();
        var orderItemService = new OrderItemService(db);
        await orderItemService.RemoveItemAsync(orderItemId);
    }
}
