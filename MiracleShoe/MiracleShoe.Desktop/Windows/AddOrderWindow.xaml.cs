using MiracleShoe.Application.DTOs;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

namespace MiracleShoe.Desktop.Windows;

public partial class AddOrderWindow : Window
{
    private readonly ObservableCollection<CartItem> _newOrderItems = [];
    private List<ProductDto> _allProducts = [];
    private bool _isOpeningDetails;

    public int? CreatedOrderId { get; private set; }

    public AddOrderWindow()
    {
        InitializeComponent();
        NewOrderItemsGrid.ItemsSource = _newOrderItems;
        Loaded += AddOrderWindow_Loaded;
    }

    private async void AddOrderWindow_Loaded(object sender, RoutedEventArgs e)
    {
        UpdateTotal();
        try
        {
            var users = await AppService.GetUsersAsync();
            ClientComboBox.ItemsSource = users;
            if (users.Count > 0)
            {
                ClientComboBox.SelectedItem = OrderState.CurrentUser != null
                    ? users.FirstOrDefault(u => u.UserId == OrderState.CurrentUser.UserId) ?? users[0]
                    : users[0];
            }

            await LoadCatalogAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Ошибка загрузки данных для создания заказа. Подробности: {ex.Message}",
                "Ошибка загрузки",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private async Task LoadCatalogAsync()
    {
        _allProducts = await AppService.GetProductsAsync();
        ApplyNameSearch();
    }

    private void ApplyNameSearch()
    {
        string query = SearchTextBox.Text.Trim();
        IEnumerable<ProductDto> filtered = _allProducts;

        if (!string.IsNullOrWhiteSpace(query))
        {
            filtered = filtered.Where(p => p.ProductName.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        CatalogListBox.ItemsSource = filtered.Select(p => new ProductDisplayItem(p)).ToList();
    }

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        ApplyNameSearch();
    }

    private async void CatalogListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isOpeningDetails || CatalogListBox.SelectedItem is not ProductDisplayItem item)
        {
            return;
        }

        _isOpeningDetails = true;
        try
        {
            OrderWindow detailsWindow = new(item.ProductId, _newOrderItems, isManagerOrderCreation: true)
            {
                Owner = this
            };
            detailsWindow.ShowDialog();
            NewOrderItemsGrid.Items.Refresh();
            UpdateTotal();
            await LoadCatalogAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка открытия карточки товара: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            CatalogListBox.SelectedItem = null;
            _isOpeningDetails = false;
        }
    }

    private void RemoveItem_Click(object sender, RoutedEventArgs e)
    {
        if (NewOrderItemsGrid.SelectedItem is not CartItem item)
        {
            MessageBox.Show("Выберите позицию для удаления.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _newOrderItems.Remove(item);
        UpdateTotal();
    }

    private async void SaveOrderButton_Click(object sender, RoutedEventArgs e)
    {
        if (ClientComboBox.SelectedItem is not UserDto client)
        {
            MessageBox.Show("Выберите клиента для оформления заказа.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (_newOrderItems.Count == 0)
        {
            MessageBox.Show("Добавьте в заказ хотя бы одну товарную позицию из каталога.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            CreateOrderDto request = new()
            {
                UserId = client.UserId,
                Items = _newOrderItems.Select(i => new CreateOrderItemDto
                {
                    StockItemId = i.StockItemId,
                    Quantity = i.Quantity
                }).ToList()
            };

            CreatedOrderId = await AppService.CreateOrderAsync(request);
            MessageBox.Show(
                $"Заказ №{CreatedOrderId} для клиента «{client.FullName}» успешно создан.",
                "Заказ создан",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось создать заказ. Подробности: {ex.Message}",
                "Ошибка сохранения",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        if (_newOrderItems.Count > 0)
        {
            MessageBoxResult confirm = MessageBox.Show(
                "Отменить создание заказа? Добавленные позиции будут потеряны.",
                "Подтверждение отмены",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (confirm != MessageBoxResult.Yes)
            {
                return;
            }
        }

        DialogResult = false;
        Close();
    }

    private void UpdateTotal()
    {
        decimal sum = _newOrderItems.Sum(i => i.LineTotal);
        TotalText.Text = $"Итого по заказу: {sum:N2} ₽";
    }
}
