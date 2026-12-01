using System.Collections.ObjectModel;
using System.Windows.Input;
using MiracleShoes.Infrastructure;
using MiracleShoes.Models;
using MiracleShoes.Services;

namespace MiracleShoes.ViewModels;

/// <summary>Строка состава в окне редактирования заказа.</summary>
public sealed class EditOrderLineViewModel : ViewModelBase
{
    private int _quantity;

    public EditOrderLineViewModel(int id, int stockItemId, string productName, string manufacturer,
                                  string sizeText, int quantity, decimal unitPrice, int maxQuantity)
    {
        Id = id;
        StockItemId = stockItemId;
        ProductName = productName;
        Manufacturer = manufacturer;
        SizeText = sizeText;
        _quantity = quantity;
        UnitPrice = unitPrice;
        MaxQuantity = maxQuantity;
    }

    /// <summary>0 — позиция добавлена в этом окне и ещё не сохранена.</summary>
    public int Id { get; }
    public int StockItemId { get; }
    public string ProductName { get; }
    public string Manufacturer { get; }
    public string SizeText { get; }
    public decimal UnitPrice { get; }

    /// <summary>Сколько всего можно поставить в этот заказ: остаток на складе + уже заказанное.</summary>
    public int MaxQuantity { get; }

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

    public decimal Sum => UnitPrice * Quantity;
    public string UnitPriceText => Formatting.Money(UnitPrice);
    public string SumText => Formatting.Money(Sum);
}

/// <summary>
/// Редактирование заказа (только администратор): дата, клиент, состав —
/// изменить количество, удалить позицию, добавить позицию.
/// </summary>
public sealed class OrderEditViewModel : ViewModelBase, IDialogViewModel
{
    private readonly AppServices _services;
    private readonly int _orderId;

    /// <summary>Сколько каждой товарной позиции было в заказе до редактирования.</summary>
    private readonly Dictionary<int, int> _originalQuantities = new();

    private DateTime? _orderDate;
    private User? _selectedClient;
    private Product? _newProduct;
    private StockItem? _newStock;
    private int _newQuantity = 1;

    public OrderEditViewModel(AppServices services, int orderId)
    {
        _services = services;
        _orderId = orderId;

        Lines.CollectionChanged += (_, _) => RefreshTotal();

        IncreaseCommand = new RelayCommand(p => ChangeQuantity(p as EditOrderLineViewModel, +1),
                                           p => p is EditOrderLineViewModel line && line.Quantity < line.MaxQuantity);
        DecreaseCommand = new RelayCommand(p => ChangeQuantity(p as EditOrderLineViewModel, -1),
                                           p => p is EditOrderLineViewModel line && line.Quantity > 1);
        RemoveLineCommand = new RelayCommand(p =>
        {
            if (p is EditOrderLineViewModel line)
                Lines.Remove(line);
        });
        AddLineCommand = new RelayCommand(AddLine, () => NewProduct is not null && NewStock is not null && NewQuantity >= 1);
        SaveCommand = new AsyncRelayCommand(SaveAsync, () => !IsBusy);
        CancelCommand = new RelayCommand(() => CloseRequested?.Invoke(this, false));
    }

    public event EventHandler<bool>? CloseRequested;

    public string Title => $"Редактирование заказа № {_orderId}";

    public int OrderId => _orderId;

    public ObservableCollection<User> Clients { get; } = new();

    public ObservableCollection<EditOrderLineViewModel> Lines { get; } = new();

    /// <summary>Товары для добавления новой позиции.</summary>
    public ObservableCollection<Product> Products { get; } = new();

    public DateTime? OrderDate
    {
        get => _orderDate;
        set => SetProperty(ref _orderDate, value);
    }

    public User? SelectedClient
    {
        get => _selectedClient;
        set => SetProperty(ref _selectedClient, value);
    }

    public Product? NewProduct
    {
        get => _newProduct;
        set
        {
            if (!SetProperty(ref _newProduct, value))
                return;

            OnPropertyChanged(nameof(NewProductSizes));
            NewStock = value?.Stock.FirstOrDefault(s => Available(s) > 0) ?? value?.Stock.FirstOrDefault();
        }
    }

    public IReadOnlyList<StockItem> NewProductSizes =>
        NewProduct?.Stock ?? (IReadOnlyList<StockItem>)Array.Empty<StockItem>();

    public StockItem? NewStock
    {
        get => _newStock;
        set => SetProperty(ref _newStock, value);
    }

    public int NewQuantity
    {
        get => _newQuantity;
        set => SetProperty(ref _newQuantity, value);
    }

    public string TotalText =>
        $"Итого: {Lines.Sum(l => l.Quantity)} шт. на сумму {Formatting.Money(Lines.Sum(l => l.Sum))}";

    public ICommand IncreaseCommand { get; }
    public ICommand DecreaseCommand { get; }
    public ICommand RemoveLineCommand { get; }
    public ICommand AddLineCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand CancelCommand { get; }

    /// <summary>Загружает заказ, клиентов и каталог до открытия окна.</summary>
    public async Task LoadAsync()
    {
        var order = await _services.Orders.GetOrderAsync(_orderId)
                    ?? throw new InvalidOperationException($"Заказ № {_orderId} не найден — возможно, его уже удалили.");
        var users = await _services.Users.GetAllAsync();
        var lines = await _services.Orders.GetOrderLinesAsync(_orderId);
        var products = await _services.Products.GetCatalogAsync();

        foreach (var user in users)
            Clients.Add(user);
        foreach (var product in products)
            Products.Add(product);

        OrderDate = order.OrderDate;
        SelectedClient = Clients.FirstOrDefault(c => c.Id == order.ClientId);

        foreach (var line in lines)
        {
            _originalQuantities[line.StockItemId] = line.Quantity;
            Lines.Add(new EditOrderLineViewModel(line.Id, line.StockItemId, line.ProductName, line.Manufacturer,
                                                 line.SizeText, line.Quantity, line.UnitPrice,
                                                 line.InStock + line.Quantity));
        }
    }

    /// <summary>Сколько этой позиции можно иметь в заказе: остаток + то, что уже было в заказе.</summary>
    private int Available(StockItem stock) =>
        stock.Quantity + _originalQuantities.GetValueOrDefault(stock.Id);

    private void ChangeQuantity(EditOrderLineViewModel? line, int delta)
    {
        if (line is null)
            return;

        var quantity = line.Quantity + delta;
        if (quantity < 1 || quantity > line.MaxQuantity)
            return;

        line.Quantity = quantity;
        RefreshTotal();
    }

    private void AddLine()
    {
        if (NewProduct is not { } product || NewStock is not { } stock)
            return;

        if (NewQuantity < 1)
        {
            _services.Dialogs.ShowError("Количество должно быть не меньше 1.");
            return;
        }

        var available = Available(stock);
        var existing = Lines.FirstOrDefault(l => l.StockItemId == stock.Id);
        var already = existing?.Quantity ?? 0;

        if (already + NewQuantity > available)
        {
            _services.Dialogs.ShowError(
                $"Размер {stock.SizeText}: можно заказать не более {available} шт." +
                (already > 0 ? $" В заказе уже {already} шт." : string.Empty));
            return;
        }

        if (existing is not null)
        {
            existing.Quantity += NewQuantity;
        }
        else
        {
            Lines.Add(new EditOrderLineViewModel(0, stock.Id, product.Name, product.Manufacturer,
                                                 stock.SizeText, NewQuantity, product.Price, available));
        }

        NewQuantity = 1;
        RefreshTotal();
    }

    private async Task SaveAsync()
    {
        if (OrderDate is not { } date)
        {
            _services.Dialogs.ShowError("Укажите дату заказа.");
            return;
        }

        if (date.Date > DateTime.Today)
        {
            _services.Dialogs.ShowError("Дата заказа не может быть позже сегодняшнего дня.");
            return;
        }

        if (SelectedClient is not { } client)
        {
            _services.Dialogs.ShowError("Выберите клиента.");
            return;
        }

        if (Lines.Count == 0)
        {
            _services.Dialogs.ShowError("В заказе должна быть хотя бы одна позиция.\n" +
                                        "Чтобы отменить заказ целиком, удалите его в списке заказов.");
            return;
        }

        var lines = Lines.Select(l => new EditedOrderLine(l.Id, l.StockItemId, l.Quantity, l.UnitPrice)).ToList();

        IsBusy = true;
        try
        {
            await _services.Orders.UpdateOrderAsync(_orderId, client.Id, date.Date, lines);
        }
        finally
        {
            IsBusy = false;
        }

        CloseRequested?.Invoke(this, true);
    }

    private void RefreshTotal() => OnPropertyChanged(nameof(TotalText));
}
