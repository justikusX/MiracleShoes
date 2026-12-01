namespace MiracleShoes.Models;

/// <summary>Позиция в составе заказа (представление v_order_lines).</summary>
public sealed class OrderLine
{
    public int Id { get; init; }
    public int OrderId { get; init; }
    public int StockItemId { get; init; }
    public int ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public string Manufacturer { get; init; } = string.Empty;
    public decimal Size { get; init; }
    public int Quantity { get; init; }
    public decimal UnitPrice { get; init; }

    /// <summary>Сколько этой позиции сейчас осталось на складе (кроме уже заказанного).</summary>
    public int InStock { get; init; }

    public decimal Sum => Quantity * UnitPrice;

    public string SizeText => Formatting.Size(Size);
    public string UnitPriceText => Formatting.Money(UnitPrice);
    public string SumText => Formatting.Money(Sum);
}

/// <summary>Новая позиция заказа для сохранения в базу.</summary>
public sealed record NewOrderLine(int StockItemId, int Quantity, decimal UnitPrice);

/// <summary>Позиция редактируемого заказа. Id = 0 — позиция добавлена при редактировании.</summary>
public sealed record EditedOrderLine(int Id, int StockItemId, int Quantity, decimal UnitPrice);
