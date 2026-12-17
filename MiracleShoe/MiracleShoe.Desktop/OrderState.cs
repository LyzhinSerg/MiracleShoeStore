using MiracleShoe.Application.DTOs;
using System.Collections.ObjectModel;

namespace MiracleShoe.Desktop;

public static class OrderState
{
    public static UserDto? CurrentUser { get; set; }
    public static ObservableCollection<CartItem> CartItems { get; } = [];

    public static bool IsAuthorized => CurrentUser != null;
    public static bool IsManager => CurrentUser?.RoleName == "Менеджер";
    public static bool IsAdmin => CurrentUser?.RoleName == "Администратор";
    public static bool CanManageOrders => IsManager || IsAdmin;

    public static void Reset()
    {
        CurrentUser = null;
        CartItems.Clear();
    }
}
