using MiracleShoe.Application.DTOs;
using System.IO;
using System.Windows.Media;

namespace MiracleShoe.Desktop;

public class ProductDisplayItem(ProductDto source)
{
    public ProductDto Source { get; } = source;

    public int ProductId => Source.ProductId;
    public string Header => $"{Source.ManufacturerName} | {Source.ProductName}";
    public string Category => $"Категория: {Source.CategoryName}";
    public string QuantityText => $"Количество: {Source.QuantityLabel}";
    public string StockCountText => $"Доступно пар: {Source.TotalQuantity}";
    public string Composition => $"Состав: {Source.Composition}";
    public string PriceText => $"{Source.DiscountedPrice:N2} ₽";

    public string PriceToolTip => Source.HasDiscount
        ? $"Базовая цена: {Source.BasePrice:N2} ₽ (скидка 25% — не было заказов в прошлом месяце)"
        : "Скидка не применяется (по модели были заказы в прошлом месяце)";

    public Brush BackgroundBrush => Source.IsLowStock
        ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF8080"))
        : Brushes.White;

    public string ResolvedImagePath => ResolveImagePath(Source.ImagePath);

    public static string ResolveImagePath(string? imageFileName)
    {
        string imagesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
        if (!string.IsNullOrWhiteSpace(imageFileName))
        {
            string fullPath = Path.Combine(imagesDir, imageFileName);
            if (File.Exists(fullPath))
            {
                return fullPath;
            }
        }

        return Path.Combine(imagesDir, "picture.png");
    }
}
