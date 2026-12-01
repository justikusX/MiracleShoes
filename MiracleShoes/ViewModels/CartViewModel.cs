using System.Collections.ObjectModel;
using System.Windows.Input;
using MiracleShoes.Infrastructure;
using MiracleShoes.Models;
using MiracleShoes.Services;

namespace MiracleShoes.ViewModels;

/// <summary>
/// Оформление заказа: добавленные из каталога позиции, изменение количества, удаление.
/// Авторизованный пользователь оформляет заказ на себя,
/// менеджер и администратор — новый заказ на выбранного клиента.
/// </summary>
public sealed class CartViewModel : PageViewModelBase
{
    private readonly Cart _cart;
    private readonly Action<PageKind> _navigate;
    private User? _selectedClient;
    private DateTime? _orderDate = DateTime.Today;

    public CartViewModel(AppServices services, Cart cart, Action<PageKind> navigate)
        : base(services, "Оформление заказа")
    {
        _cart = cart;
        _navigate = navigate;
        _cart.Changed += (_, _) => RefreshTotals();

        IncreaseCommand = new RelayCommand(p => ChangeQuantity(p as CartLine, +1),
                                           p => p is CartLine line && line.Quantity < line.MaxQuantity);
        DecreaseCommand = new RelayCommand(p => ChangeQuantity(p as CartLine, -1),
                                           p => p is CartLine line && line.Quantity > 1);
        RemoveCommand = new RelayCommand(p => Remove(p as CartLine), p => p is CartLine);
        ClearCommand = new RelayCommand(Clear, () => !IsEmpty);
        PlaceOrderCommand = new AsyncRelayCommand(PlaceOrderAsync, () => !IsEmpty && !IsBusy);
        GoToCatalogCommand = new RelayCommand(() => _navigate(PageKind.Catalog));
    }

    public ObservableCollection<CartLine> Lines => _cart.Lines;

    /// <summary>Менеджер/администратор выбирает клиента и дату; пользователь оформляет на себя сегодня.</summary>
    public bool IsStaff => Services.Session.CanManageOrders;

    public string CurrentUserName => Services.Session.CurrentUser?.FullName ?? string.Empty;

    public ObservableCollection<User> Clients { get; } = new();

    public User? SelectedClient
    {
        get => _selectedClient;
        set => SetProperty(ref _selectedClient, value);
    }

    public DateTime? OrderDate
    {
        get => _orderDate;
        set => SetProperty(ref _orderDate, value);
    }

    public bool IsEmpty => Lines.Count == 0;

    public string TotalText =>
        $"Итого: {_cart.TotalQuantity} шт. на сумму {Formatting.Money(_cart.Total)}";

    public ICommand IncreaseCommand { get; }
    public ICommand DecreaseCommand { get; }
    public ICommand RemoveCommand { get; }
    public ICommand ClearCommand { get; }
    public ICommand PlaceOrderCommand { get; }
    public ICommand GoToCatalogCommand { get; }

    public override async Task OnNavigatedToAsync()
    {
        RefreshTotals();
        if (!IsStaff || Clients.Count > 0)
            return;

        IsBusy = true;
        try
        {
            var users = await Services.Users.GetAllAsync();
            Clients.Clear();
            foreach (var user in users)
                Clients.Add(user);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ChangeQuantity(CartLine? line, int delta)
    {
        if (line is null)
            return;

        var quantity = line.Quantity + delta;
        if (quantity < 1 || quantity > line.MaxQuantity)
            return;
        _cart.SetQuantity(line, quantity);
    }

    private void Remove(CartLine? line)
    {
        if (line is not null)
            _cart.Remove(line);
    }

    private void Clear()
    {
        if (Services.Dialogs.Confirm("Удалить из заказа все позиции?"))
            _cart.Clear();
    }

    private async Task PlaceOrderAsync()
    {
        var client = IsStaff ? SelectedClient : Services.Session.CurrentUser;
        if (client is null)
        {
            Services.Dialogs.ShowError("Выберите клиента, на которого оформляется заказ.");
            return;
        }

        var date = IsStaff ? (OrderDate ?? DateTime.Today).Date : DateTime.Today;
        if (date > DateTime.Today)
        {
            Services.Dialogs.ShowError("Дата заказа не может быть позже сегодняшнего дня.");
            return;
        }

        var lines = Lines.Select(l => new NewOrderLine(l.Stock.Id, l.Quantity, l.UnitPrice)).ToList();
        var totalText = TotalText;

        int orderId;
        IsBusy = true;
        try
        {
            orderId = await Services.Orders.CreateOrderAsync(client.Id, date, lines);
        }
        finally
        {
            IsBusy = false;
        }

        _cart.Clear();
        SelectedClient = null;
        OrderDate = DateTime.Today;
        Services.Dialogs.ShowInfo($"Заказ № {orderId} оформлен.\n\nКлиент: {client.FullName}\n" +
                                  $"Дата: {Formatting.Date(date)}\n{totalText}");

        _navigate(IsStaff ? PageKind.Orders : PageKind.Catalog);
    }

    private void RefreshTotals()
    {
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(TotalText));
        CommandManager.InvalidateRequerySuggested();
    }
}
