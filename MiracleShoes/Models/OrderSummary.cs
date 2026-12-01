namespace MiracleShoes.Models;

/// <summary>Строка списка заказов (представление v_orders).</summary>
public sealed class OrderSummary
{
    public int Id { get; init; }
    public DateTime OrderDate { get; init; }
    public int ClientId { get; init; }
    public string ClientFullName { get; init; } = string.Empty;
    public int PositionsCount { get; init; }
    public int TotalQuantity { get; init; }
    public decimal TotalSum { get; init; }

    public string DateText => Formatting.Date(OrderDate);
    public string TotalSumText => Formatting.Money(TotalSum);
}
