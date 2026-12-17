using MiracleShoe.Application.DTOs;
using System.Windows;
using System.Windows.Controls;

namespace MiracleShoe.Desktop.Windows;

public partial class OrderManagementWindow : Window
{
    public OrderManagementWindow()
    {
        InitializeComponent();
        ConfigureAdminAccess();
        Loaded += async (_, _) => await LoadOrdersAsync();
    }

    private void ConfigureAdminAccess()
    {
        bool isAdmin = OrderState.IsAdmin;
        OrderDatePicker.IsEnabled = isAdmin;
        SaveDateButton.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
        RemoveItemButton.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
    }

    private async Task LoadOrdersAsync(int? selectOrderId = null)
    {
        try
        {
            var orders = await AppService.GetOrdersAsync();
            OrdersGrid.ItemsSource = orders;

            if (selectOrderId.HasValue)
            {
                OrderDto? target = orders.FirstOrDefault(o => o.OrderId == selectOrderId.Value);
                OrdersGrid.SelectedItem = target;
            }
            else if (orders.Count > 0 && OrdersGrid.SelectedItem == null)
            {
                OrdersGrid.SelectedIndex = 0;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Ошибка загрузки списка заказов. Подробности: {ex.Message}",
                "Ошибка загрузки",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void OrdersGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (OrdersGrid.SelectedItem is OrderDto order)
        {
            OrderDatePicker.SelectedDate = order.OrderDate;
            OrderItemsGrid.ItemsSource = order.Items;
            SelectedOrderTotalText.Text = $"Итого по заказу: {order.TotalAmount:N2} ₽";
        }
        else
        {
            OrderDatePicker.SelectedDate = null;
            OrderItemsGrid.ItemsSource = null;
            SelectedOrderTotalText.Text = string.Empty;
        }
    }

    private async void AddOrder_Click(object sender, RoutedEventArgs e)
    {
        AddOrderWindow addOrderWindow = new()
        {
            Owner = this
        };

        if (addOrderWindow.ShowDialog() == true)
        {
            await LoadOrdersAsync(addOrderWindow.CreatedOrderId);
        }
    }

    private async void SaveDate_Click(object sender, RoutedEventArgs e)
    {
        if (OrdersGrid.SelectedItem is not OrderDto order)
        {
            MessageBox.Show("Выберите заказ из списка для изменения даты.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (OrderDatePicker.SelectedDate == null)
        {
            MessageBox.Show("Укажите корректную дату заказа.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await AppService.UpdateOrderDateAsync(order.OrderId, OrderDatePicker.SelectedDate.Value);
            MessageBox.Show("Дата заказа обновлена.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            await LoadOrdersAsync(order.OrderId);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось обновить дату заказа. Подробности: {ex.Message}",
                "Ошибка сохранения",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private async void DeleteOrder_Click(object sender, RoutedEventArgs e)
    {
        if (OrdersGrid.SelectedItem is not OrderDto order)
        {
            MessageBox.Show("Выберите заказ для удаления.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        MessageBoxResult confirm = MessageBox.Show(
            $"Вы уверены, что хотите удалить заказ №{order.OrderId} ({order.ClientFullName})? Это действие необратимо. Заказанные пары будут возвращены на склад.",
            "Подтверждение удаления",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            await AppService.DeleteOrderAsync(order.OrderId);
            MessageBox.Show($"Заказ №{order.OrderId} удалён, остатки возвращены на склад.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            await LoadOrdersAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось удалить заказ.Подробности: {ex.Message}",
                "Ошибка удаления",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private async void RemoveItem_Click(object sender, RoutedEventArgs e)
    {
        if (OrdersGrid.SelectedItem is not OrderDto order)
        {
            MessageBox.Show("Выберите заказ из списка.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (OrderItemsGrid.SelectedItem is not OrderItemDto item)
        {
            MessageBox.Show("Выберите товарную позицию для удаления из заказа.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        MessageBoxResult confirm = MessageBox.Show(
            $"Удалить позицию «{item.ProductName}» (размер {item.SizeValue}, {item.Quantity} шт.) из заказа №{order.OrderId}? Это действие необратимо. Товар вернётся на склад.",
            "Подтверждение удаления",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            await AppService.DeleteOrderItemAsync(item.OrderItemId);
            MessageBox.Show("Позиция удалена из заказа, остаток пересчитан.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            await LoadOrdersAsync(order.OrderId);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось удалить позицию заказа. Подробности: {ex.Message}",
                "Ошибка удаления",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
