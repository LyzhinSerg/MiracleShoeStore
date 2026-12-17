using MiracleShoe.Application.DTOs;
using MiracleShoe.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace MiracleShoe.Application.Services;

public class UserService(DatabaseContext context)
{
    public async Task<UserDto?> AuthenticateByLoginAsync(string login)
    {
        var user = await context.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Login == login.Trim());

        if (user == null)
        {
            return null;
        }

        return new UserDto
        {
            UserId = user.UserId,
            LastName = user.LastName,
            FirstName = user.FirstName,
            MiddleName = user.MiddleName,
            FullName = user.FullName,
            Login = user.Login,
            RoleName = user.Role.RoleName
        };
    }

    public async Task<List<UserDto>> GetAllAsync()
    {
        return await context.Users
            .Include(u => u.Role)
            .OrderBy(u => u.LastName)
            .Select(u => new UserDto
            {
                UserId = u.UserId,
                LastName = u.LastName,
                FirstName = u.FirstName,
                MiddleName = u.MiddleName,
                FullName = (u.LastName + " " + u.FirstName + " " + (u.MiddleName ?? "")).Trim(),
                Login = u.Login,
                RoleName = u.Role.RoleName
            })
            .ToListAsync();
    }
}