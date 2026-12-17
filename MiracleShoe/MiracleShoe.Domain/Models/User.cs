namespace MiracleShoe.Domain.Models;

public class User
{
    public int UserId { get; set; }
    public string LastName { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string Login { get; set; } = string.Empty;
    public int RoleId { get; set; }
    public Role Role { get; set; } = null!;
    public ICollection<Order> Orders { get; set; } = [];

    public string FullName => $"{LastName} {FirstName} {MiddleName}".Trim();
}