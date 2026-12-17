using MiracleShoe.Application.DTOs;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace MiracleShoe.Desktop.Windows;

public partial class OrderWindow : Window
{
    private readonly int? _productId;
    private readonly ObservableCollection<CartItem> _targetCart;
    private readonly bool _isManagerOrderCreation;
    private ProductDto? _product;

    public OrderWindow(int? productId, ObservableCollection<CartItem>? targetCart = null, bool isManagerOrderCreation = false)
    {
        InitializeComponent();
        _productId = productId;
        _targetCart = targetCart ?? OrderState.CartItems;
        _isManagerOrderCreation = isManagerOrderCreation;
        Loaded += OrderWindow_Loaded;
    }

    private async void OrderWindow_Loaded(object sender, RoutedEventArgs e)
    {
        CartGrid.ItemsSource = _targetCart;
        UpdateTotal();

        if (_isManagerOrderCreation)
        {
            CancelOrderButton.Visibility = Visibility.Collapsed;
            ConfirmOrderButton.Visibility = Visibility.Collapsed;
            BackButton.Content = "Готово";
        }

        if (_productId == null)
        {
            ProductPanel.Visibility = Visibility.Collapsed;
            return;
        }

        try
        {
            _product = await AppService.GetProductByIdAsync(_productId.Value);
            if (_product == null)
            {
                MessageBox.Show(
                    "Выбранный товар не найден в базе данных. Возможно, каталог был изменён.",
                    "Ошибка загрузки",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                Close();
                return;
            }

            Title = $"Чудо Обувь — {_product.ProductName}";
            ProductTitleText.Text = $"{_product.ManufacturerName} | {_product.ProductName}";
            ProductPriceText.Text = $"Цена со скидкой: {_product.DiscountedPrice:N2} ₽";
            ProductMetaText.Text = $"Категория: {_product.CategoryName}";
            ProductCompositionText.Text = $"Состав: {_product.Composition}";
            ProductDescriptionText.Text = $"Описание: {_product.Description}";
            LoadProductImage(_product.ImagePath);

            SizeRangeText.Text = _product.StockItems.Count > 0
                ? "Размерный ряд: " + string.Join(", ", _product.StockItems.Select(s => s.SizeValue))
                : "Размерный ряд: нет данных";

            List<StockItemDto> available = _product.StockItems.Where(s => s.Quantity > 0).ToList();
            SizesComboBox.ItemsSource = available;
            SizesComboBox.DisplayMemberPath = "SizeValue";
            if (available.Count > 0)
            {
                SizesComboBox.SelectedIndex = 0;
            }
            else
            {
                AddPositionButton.IsEnabled = false;
                QuantityHintText.Text = "Нет доступных для заказа размеров данной модели.";
                QuantityHintText.Visibility = Visibility.Visible;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Ошибка загрузки данных товара. Подробности: { ex.Message}",
                "Ошибка",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void LoadProductImage(string? imagePath)
    {
        string resolved = ProductDisplayItem.ResolveImagePath(imagePath);
        try
        {
            BitmapImage bitmap = new();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(resolved, UriKind.Absolute);
            bitmap.EndInit();
            ProductImage.Source = bitmap;
        }
        catch
        {
            string fallback = ProductDisplayItem.ResolveImagePath(null);
            ProductImage.Source = new BitmapImage(new Uri(fallback, UriKind.Absolute));
        }
    }

    // Блокируем ввод любых символов, кроме цифр, чтобы исключить некорректное количество
    private void QuantityTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        if (!e.Text.All(char.IsDigit))
        {
            e.Handled = true;
            ShowQuantityHint("Допустимы только целые положительные цифры (0–9).");
        }
    }

    private void QuantityTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Space)
        {
            e.Handled = true;
            ShowQuantityHint("Пробелы в поле количества недопустимы.");
        }
    }

    private void QuantityTextBox_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        if (!e.DataObject.GetDataPresent(DataFormats.Text))
        {
            e.CancelCommand();
            return;
        }

        string text = e.DataObject.GetData(DataFormats.Text)?.ToString() ?? string.Empty;
        if (string.IsNullOrEmpty(text) || !text.All(char.IsDigit))
        {
            e.CancelCommand();
            MessageBox.Show(
                "Нельзя вставить нечисловое значение. Введите целое положительное количество пар (например, 1).",
                "Ошибка ввода",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void QuantityTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (QuantityHintText != null && int.TryParse(QuantityTextBox.Text, out int val) && val > 0)
        {
            QuantityHintText.Visibility = Visibility.Collapsed;
        }
    }

    private void ShowQuantityHint(string text)
    {
        QuantityHintText.Text = text;
        QuantityHintText.Visibility = Visibility.Visible;
    }

    private void AddPosition_Click(object sender, RoutedEventArgs e)
    {
        if (_product == null || SizesComboBox.SelectedItem is not StockItemDto stock)
        {
            MessageBox.Show(
                "Выберите доступный размер обуви из выпадающего списка.",
                "Предупреждение",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(QuantityTextBox.Text.Trim(), out int qty) || qty <= 0)
        {
            MessageBox.Show(
                "Введите корректное целое положительное количество пар (минимум 1).",
                "Ошибка ввода",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        // Проверяем суммарное количество выбранного размера с учётом уже добавленных позиций
        CartItem? existing = _targetCart.FirstOrDefault(c => c.StockItemId == stock.StockItemId);
        int requestedTotal = qty + (existing?.Quantity ?? 0);

        if (requestedTotal > stock.Quantity)
        {
            MessageBox.Show(
                $"На складе доступно только {stock.Quantity} пар(ы) размера {stock.SizeValue}. Уменьшите количество или удалите часть из корзины.",
                "Недостаточно товара",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        if (existing != null)
        {
            existing.Quantity += qty;
            existing.MaxAvailableQuantity = stock.Quantity;
            CartGrid.Items.Refresh();
        }
        else
        {
            _targetCart.Add(new CartItem
            {
                StockItemId = stock.StockItemId,
                ProductName = _product.ProductName,
                ManufacturerName = _product.ManufacturerName,
                SizeValue = stock.SizeValue,
                Quantity = qty,
                MaxAvailableQuantity = stock.Quantity,
                UnitPrice = _product.DiscountedPrice
            });
        }

        UpdateTotal();
        MessageBox.Show(
            $"Позиция «{_product.ProductName}» (размер {stock.SizeValue}, {qty} шт.) добавлена в заказ.",
            "Позиция добавлена",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private void DecreaseQty_Click(object sender, RoutedEventArgs e)
    {
        if (CartGrid.SelectedItem is not CartItem item)
        {
            MessageBox.Show("Выберите позицию в таблице заказа для изменения количества.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (item.Quantity > 1)
        {
            item.Quantity -= 1;
            CartGrid.Items.Refresh();
            UpdateTotal();
            return;
        }

        MessageBoxResult confirm = MessageBox.Show(
            $"Количество станет равным 0. Удалить позицию «{item.ProductName}» (размер {item.SizeValue}) из заказа?",
            "Удаление позиции",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm == MessageBoxResult.Yes)
        {
            _targetCart.Remove(item);
            UpdateTotal();
        }
    }

    private void IncreaseQty_Click(object sender, RoutedEventArgs e)
    {
        if (CartGrid.SelectedItem is not CartItem item)
        {
            MessageBox.Show("Выберите позицию в таблице заказа для изменения количества.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (item.Quantity >= item.MaxAvailableQuantity)
        {
            MessageBox.Show(
                $"Для модели «{item.ProductName}» (размер {item.SizeValue}) доступно максимум {item.MaxAvailableQuantity} пар(ы).",
                "Недостаточно товара",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        item.Quantity += 1;
        CartGrid.Items.Refresh();
        UpdateTotal();
    }

    private void RemoveCartItem_Click(object sender, RoutedEventArgs e)
    {
        if (CartGrid.SelectedItem is not CartItem item)
        {
            MessageBox.Show("Выберите позицию в таблице заказа для удаления.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        MessageBoxResult confirm = MessageBox.Show(
            $"Удалить позицию «{item.ProductName}» (размер {item.SizeValue}) из заказа?",
            "Подтверждение удаления",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm == MessageBoxResult.Yes)
        {
            _targetCart.Remove(item);
            UpdateTotal();
        }
    }

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void CancelOrder_Click(object sender, RoutedEventArgs e)
    {
        if (_targetCart.Count > 0)
        {
            MessageBoxResult confirm = MessageBox.Show(
                "Вы действительно хотите отказаться от заказа? Все добавленные позиции будут удалены из корзины.",
                "Отмена заказа",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (confirm != MessageBoxResult.Yes)
            {
                return;
            }
        }

        _targetCart.Clear();
        Close();
    }

    private async void ConfirmOrder_Click(object sender, RoutedEventArgs e)
    {
        if (_targetCart.Count == 0 || OrderState.CurrentUser == null)
        {
            MessageBox.Show(
                "Невозможно подтвердить пустой заказ. Добавьте хотя бы одну товарную позицию.",
                "Предупреждение",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        try
        {
            CreateOrderDto request = new()
            {
                UserId = OrderState.CurrentUser.UserId,
                Items = _targetCart.Select(i => new CreateOrderItemDto
                {
                    StockItemId = i.StockItemId,
                    Quantity = i.Quantity
                }).ToList()
            };

            int orderId = await AppService.CreateOrderAsync(request);
            _targetCart.Clear();
            MessageBox.Show(
                $"Заказ №{orderId} успешно оформлен! Данные каталога обновлены.",
                "Заказ оформлен",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось оформить заказ. Проверьте остатки и подключение к базе данных. Подробности: {ex.Message}",
                "Ошибка оформления",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void UpdateTotal()
    {
        decimal sum = _targetCart.Sum(i => i.LineTotal);
        TotalText.Text = $"Итого: {sum:N2} ₽";
    }
}
