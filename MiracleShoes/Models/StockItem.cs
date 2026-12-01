namespace MiracleShoes.Models;

/// <summary>Товарная позиция: модель + размер и доступное для заказа количество (stock_items).</summary>
public sealed class StockItem
{
    public int Id { get; init; }
    public int ProductId { get; init; }
    public int SizeId { get; init; }
    public decimal Size { get; init; }
    public int Quantity { get; init; }

    public string SizeText => Formatting.Size(Size);

    public string DisplayText => $"Размер {SizeText} — на складе {Quantity} шт.";

    public override string ToString() => DisplayText;
}
