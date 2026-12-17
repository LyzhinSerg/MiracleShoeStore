using MiracleShoe.Desktop.Windows;
using System.Windows;
using System.Windows.Controls;

namespace MiracleShoe.Desktop;

public partial class MainWindow : Window
{
    private bool _isLoaded;
    private bool _isOpeningDetails;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        ConfigureUi();
        await LoadCategoriesAsync();
        _isLoaded = true;
        await LoadProductsAsync();
    }

    private void ConfigureUi()
    {
        UserFullNameText.Text = OrderState.IsAuthorized ? OrderState.CurrentUser!.FullName : "Гость";
        FilterPanel.Visibility = OrderState.IsAuthorized ? Visibility.Visible : Visibility.Collapsed;
        OrderButton.Visibility = OrderState.IsAuthorized ? Visibility.Visible : Visibility.Collapsed;
        OrdersManagementButton.Visibility = OrderState.CanManageOrders ? Visibility.Visible : Visibility.Collapsed;
        UpdateCartCount();
    }

    private async Task LoadCategoriesAsync()
    {
        List<string> items = ["Все категории"];
        try
        {
            var categories = await AppService.GetCategoriesAsync();
            items.AddRange(categories.Select(c => c.CategoryName));
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось загрузить категории из базы данных.Подробности: {ex.Message}",
                "Ошибка загрузки",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }

        CategoryComboBox.ItemsSource = items;
        CategoryComboBox.SelectedIndex = 0;
    }

    private async Task LoadProductsAsync()
    {
        string? search = OrderState.IsAuthorized ? SearchTextBox.Text.Trim() : null;
        string? category = OrderState.IsAuthorized ? CategoryComboBox.SelectedItem as string : null;
        string? sort = null;

        if (OrderState.IsAuthorized)
        {
            sort = SortComboBox.SelectedIndex switch
            {
                1 => "price_asc",
                2 => "price_desc",
                _ => null
            };
        }

        try
        {
            var products = await AppService.GetProductsAsync(search, category, sort);
            ProductsListBox.ItemsSource = products.Select(p => new ProductDisplayItem(p)).ToList();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось загрузить каталог товаров.Подробности: {ex.Message}",
                "Ошибка загрузки",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private async void Filter_Changed(object sender, EventArgs e)
    {
        if (_isLoaded)
        {
            await LoadProductsAsync();
        }
    }

    private async void ProductsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isOpeningDetails || ProductsListBox.SelectedItem is not ProductDisplayItem item)
        {
            return;
        }

        _isOpeningDetails = true;
        try
        {
            if (!OrderState.IsAuthorized)
            {
                MessageBox.Show(
                    "Оформление заказа доступно только авторизованным пользователям. Вернитесь на окно входа (кнопка «Назад») и введите свой логин.",
                    "Требуется авторизация",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            OrderWindow orderWindow = new(item.ProductId)
            {
                Owner = this
            };
            orderWindow.ShowDialog();
            UpdateCartCount();
            await LoadProductsAsync();
        }
        finally
        {
            ProductsListBox.SelectedItem = null;
            _isOpeningDetails = false;
        }
    }

    private async void OrderButton_Click(object sender, RoutedEventArgs e)
    {
        if (OrderState.CartItems.Count == 0)
        {
            MessageBox.Show(
                "Корзина пуста. Нажмите на нужный товар в каталоге, чтобы выбрать размер и добавить позицию в заказ.",
                "Информация",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        OrderWindow confirmWindow = new(null)
        {
            Owner = this
        };
        confirmWindow.ShowDialog();
        UpdateCartCount();
        await LoadProductsAsync();
    }

    private async void OrdersManagementButton_Click(object sender, RoutedEventArgs e)
    {
        OrderManagementWindow managementWindow = new()
        {
            Owner = this
        };
        managementWindow.ShowDialog();
        await LoadProductsAsync();
    }

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        if (OrderState.CartItems.Count > 0)
        {
            MessageBoxResult confirm = MessageBox.Show(
                "В корзине есть неоформленные позиции. При выходе из учётной записи корзина будет очищена. Продолжить?",
                "Подтверждение выхода",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (confirm != MessageBoxResult.Yes)
            {
                return;
            }
        }

        OrderState.Reset();
        LoginWindow loginWindow = new();
        loginWindow.Show();
        Close();
    }

    private void UpdateCartCount()
    {
        int count = OrderState.CartItems.Sum(i => i.Quantity);
        OrderButton.Content = $"Корзина ({count})";
    }
}
