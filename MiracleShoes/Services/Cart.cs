using System.Collections.ObjectModel;
using MiracleShoes.Infrastructure;
using MiracleShoes.Models;

namespace MiracleShoes.Services;

/// <summary>Позиция оформляемого заказа: модель + размер + количество.</summary>
public sealed class CartLine : ViewModelBase
{
    private int _quantity;

    public CartLine(Product product, StockItem stock, int quantity)
    {
        Product = product;
        Stock = stock;
        _quantity = quantity;
    }

    public Product Product { get; }
    public StockItem Stock { get; }

    public int Quantity
    {
        get => _quantity;
        set
        {
            if (SetProperty(ref _quantity, value))
            {
                OnPropertyChanged(nameof(Sum));
                OnPropertyChanged(nameof(SumText));
            }
        }
    }

    /// <summary>Больше, чем есть на складе, заказать нельзя.</summary>
    public int MaxQuantity => Stock.Quantity;

    public string ProductName => Product.Name;
    public string Manufacturer => Product.Manufacturer;
    public string SizeText => Stock.SizeText;
    public decimal UnitPrice => Product.Price;
    public decimal Sum => UnitPrice * Quantity;
    public string UnitPriceText => Formatting.Money(UnitPrice);
    public string SumText => Formatting.Money(Sum);
}

/// <summary>
/// Оформляемый заказ («корзина»). Живёт, пока открыто главное окно:
/// при выходе из учётной записи очищается.
/// </summary>
public sealed class Cart
{
    public ObservableCollection<CartLine> Lines { get; } = new();

    /// <summary>Состав или количество изменились.</summary>
    public event EventHandler? Changed;

    public int TotalQuantity => Lines.Sum(l => l.Quantity);

    public decimal Total => Lines.Sum(l => l.Sum);

    /// <summary>Сколько пар этой товарной позиции уже добавлено в заказ.</summary>
    public int QuantityOf(int stockItemId) => Lines.Where(l => l.Stock.Id == stockItemId).Sum(l => l.Quantity);

    public void Add(Product product, StockItem stock, int quantity)
    {
        var existing = Lines.FirstOrDefault(l => l.Stock.Id == stock.Id);
        if (existing is null)
            Lines.Add(new CartLine(product, stock, quantity));
        else
            existing.Quantity += quantity;
        RaiseChanged();
    }

    public void SetQuantity(CartLine line, int quantity)
    {
        line.Quantity = quantity;
        RaiseChanged();
    }

    public void Remove(CartLine line)
    {
        Lines.Remove(line);
        RaiseChanged();
    }

    public void Clear()
    {
        Lines.Clear();
        RaiseChanged();
    }

    private void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
