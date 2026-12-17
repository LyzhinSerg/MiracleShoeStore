using MiracleShoe.DataAccess;

using MiracleShoe.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace MiracleShoe.Application.Services;

public class CategoryService(DatabaseContext context)
{
    public async Task<List<Category>> GetAllAsync()
    {
        return await context.Categories
            .OrderBy(c => c.CategoryName)
            .ToListAsync();
    }
}