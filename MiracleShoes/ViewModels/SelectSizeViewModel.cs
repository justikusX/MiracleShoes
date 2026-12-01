using System.Windows.Input;
using MiracleShoes.Infrastructure;
using MiracleShoes.Models;
using MiracleShoes.Services;

namespace MiracleShoes.ViewModels;

/// <summary>Размер, который ещё можно добавить в заказ.</summary>
public sealed class SizeOption
{
    public SizeOption(StockItem stock, int available)
    {
        Stock = stock;
        Available = available;
    }

    public StockItem Stock { get; }

    /// <summary>Остаток на складе минус то, что уже лежит в оформляемом заказе.</summary>
    public int Available { get; }

    public string Title => $"{Stock.SizeText} — доступно {Available} шт.";
}

/// <summary>Окно «В заказ»: выбор доступного размера и количества.</summary>
public sealed class SelectSizeViewModel : ViewModelBase, IDialogViewModel
{
    private SizeOption? _selectedOption;
    private int _quantity = 1;

    public SelectSizeViewModel(Product product, Cart cart)
    {
        Product = product;

        foreach (var stock in product.Stock)
        {
            var available = stock.Quantity - cart.QuantityOf(stock.Id);
            if (available > 0)
                Options.Add(new SizeOption(stock, available));
        }

        _selectedOption = Options.FirstOrDefault();

        ConfirmCommand = new RelayCommand(() => CloseRequested?.Invoke(this, true), () => IsValid);
        CancelCommand = new RelayCommand(() => CloseRequested?.Invoke(this, false));
        IncreaseCommand = new RelayCommand(() => Quantity++, () => Quantity < MaxQuantity);
        DecreaseCommand = new RelayCommand(() => Quantity--, () => Quantity > 1);
    }

    public event EventHandler<bool>? CloseRequested;

    public Product Product { get; }

    public List<SizeOption> Options { get; } = new();

    public bool HasOptions => Options.Count > 0;

    public SizeOption? SelectedOption
    {
        get => _selectedOption;
        set
        {
            if (!SetProperty(ref _selectedOption, value))
                return;

            if (Quantity > MaxQuantity)
                Quantity = Math.Max(1, MaxQuantity);
            OnPropertyChanged(nameof(MaxQuantity));
            OnPropertyChanged(nameof(HintText));
        }
    }

    public int MaxQuantity => SelectedOption?.Available ?? 0;

    public int Quantity
    {
        get => _quantity;
        set
        {
            if (!SetProperty(ref _quantity, value))
                return;

            OnPropertyChanged(nameof(SumText));
            OnPropertyChanged(nameof(HintText));
        }
    }

    public bool IsValid => SelectedOption is not null && Quantity >= 1 && Quantity <= MaxQuantity;

    public string HintText => Quantity > MaxQuantity
        ? $"Для этого размера можно заказать не более {MaxQuantity} шт."
        : $"Можно заказать от 1 до {MaxQuantity} шт.";

    public string SumText => "Сумма: " + Formatting.Money(Product.Price * Math.Max(Quantity, 0));

    public ICommand ConfirmCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand IncreaseCommand { get; }
    public ICommand DecreaseCommand { get; }
}
