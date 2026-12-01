namespace MiracleShoes.Models;

/// <summary>Товар (модель обуви) со всеми своими товарными позициями.</summary>
public sealed class Product
{
    /// <summary>Порог подсветки: суммарно по всем размерам ≤ 3 пар.</summary>
    public const int LowStockLimit = 3;

    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public string Subcategory { get; init; } = string.Empty;
    public string Manufacturer { get; init; } = string.Empty;
    public string? ImageFile { get; init; }
    public string Composition { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public decimal Price { get; init; }

    /// <summary>Все размеры модели (размерный ряд) с количеством, по возрастанию размера.</summary>
    public List<StockItem> Stock { get; } = new();

    /// <summary>Доступное для заказа количество суммарно по всем размерам.</summary>
    public int TotalQuantity => Stock.Sum(s => s.Quantity);

    public bool InStock => TotalQuantity > 0;

    /// <summary>Товар подсвечивается цветом #FF8080.</summary>
    public bool IsLowStock => TotalQuantity <= LowStockLimit;

    public string PriceText => Formatting.Money(Price);

    public string SizeRangeText =>
        Stock.Count == 0 ? "—" : string.Join(", ", Stock.Select(s => s.SizeText));

    public string AvailableSizesText
    {
        get
        {
            var available = Stock.Where(s => s.Quantity > 0).Select(s => s.SizeText).ToList();
            return available.Count == 0 ? "нет" : string.Join(", ", available);
        }
    }

    public string QuantityText => InStock ? $"{TotalQuantity} шт." : "нет в наличии";

    /// <summary>Для выпадающих списков: «Кроссовки (Топ-Топ)».</summary>
    public string DisplayName => $"{Name} ({Manufacturer})";

    public override string ToString() => DisplayName;
}
