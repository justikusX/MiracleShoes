using System.Collections.ObjectModel;
using System.Windows.Input;
using MiracleShoes.Data;
using MiracleShoes.Infrastructure;
using MiracleShoes.Models;
using MiracleShoes.Services;

namespace MiracleShoes.ViewModels;

/// <summary>
/// Заказы (менеджер и администратор): список с датой и ФИО клиента,
/// состав выбранного заказа, новый заказ, удаление.
/// Редактирование — только администратор.
/// </summary>
public sealed class OrdersViewModel : PageViewModelBase
{
    private List<OrderSummary> _all = new();
    private OrderSummary? _selectedOrder;
    private string _searchText = string.Empty;
    private string _summary = string.Empty;
    private string _linesTitle = "Состав заказа";
    private string _linesTotal = string.Empty;
    private int _linesVersion;

    public OrdersViewModel(AppServices services, Action<PageKind> navigate)
        : base(services, "Заказы")
    {
        RefreshCommand = new AsyncRelayCommand(OnNavigatedToAsync);
        NewOrderCommand = new RelayCommand(() => navigate(PageKind.Cart));
        EditOrderCommand = new AsyncRelayCommand(EditSelectedAsync, () => CanEdit && SelectedOrder is not null);
        DeleteOrderCommand = new AsyncRelayCommand(DeleteSelectedAsync, () => SelectedOrder is not null);
    }

    public bool CanEdit => Services.Session.CanEditOrders;

    public ObservableCollection<OrderSummary> Orders { get; } = new();

    public ObservableCollection<OrderLine> SelectedOrderLines { get; } = new();

    public OrderSummary? SelectedOrder
    {
        get => _selectedOrder;
        set
        {
            if (SetProperty(ref _selectedOrder, value))
                _ = LoadLinesAsync(value);
        }
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value ?? string.Empty))
                ApplyFilter(SelectedOrder?.Id);
        }
    }

    public string Summary
    {
        get => _summary;
        private set => SetProperty(ref _summary, value);
    }

    public string LinesTitle
    {
        get => _linesTitle;
        private set => SetProperty(ref _linesTitle, value);
    }

    public string LinesTotal
    {
        get => _linesTotal;
        private set => SetProperty(ref _linesTotal, value);
    }

    public ICommand RefreshCommand { get; }
    public ICommand NewOrderCommand { get; }
    public ICommand EditOrderCommand { get; }
    public ICommand DeleteOrderCommand { get; }

    public override async Task OnNavigatedToAsync()
    {
        var selectedId = SelectedOrder?.Id;
        IsBusy = true;
        try
        {
            _all = await Services.Orders.GetOrdersAsync();
        }
        finally
        {
            IsBusy = false;
        }

        ApplyFilter(selectedId);
    }

    private void ApplyFilter(int? selectId)
    {
        var text = SearchText.Trim().TrimStart('№').Trim();
        var list = text.Length == 0
            ? _all
            : _all.Where(o => o.Id.ToString() == text ||
                              o.ClientFullName.Contains(text, StringComparison.CurrentCultureIgnoreCase)).ToList();

        Orders.Clear();
        foreach (var order in list)
            Orders.Add(order);

        SelectedOrder = (selectId is int id ? Orders.FirstOrDefault(o => o.Id == id) : null) ?? Orders.FirstOrDefault();
        Summary = $"Заказов: {Orders.Count} из {_all.Count}";
    }

    private async Task LoadLinesAsync(OrderSummary? order)
    {
        var version = ++_linesVersion;
        SelectedOrderLines.Clear();

        if (order is null)
        {
            LinesTitle = "Состав заказа — выберите заказ в списке";
            LinesTotal = string.Empty;
            return;
        }

        LinesTitle = $"Состав заказа № {order.Id} от {order.DateText} — {order.ClientFullName}";
        LinesTotal = $"Итого по заказу: {order.TotalQuantity} шт. на сумму {order.TotalSumText}";

        try
        {
            var lines = await Services.Orders.GetOrderLinesAsync(order.Id);
            if (version != _linesVersion)
                return; // пользователь уже выбрал другой заказ

            foreach (var line in lines)
                SelectedOrderLines.Add(line);
        }
        catch (Exception ex)
        {
            Services.Dialogs.ShowError(DbErrors.ToUserMessage(ex));
        }
    }

    private async Task EditSelectedAsync()
    {
        if (!CanEdit || SelectedOrder is not { } order)
            return;

        var editor = new OrderEditViewModel(Services, order.Id);
        await editor.LoadAsync();

        if (Services.Dialogs.ShowDialog(editor))
            await OnNavigatedToAsync();
    }

    private async Task DeleteSelectedAsync()
    {
        if (SelectedOrder is not { } order)
            return;

        var question = $"Удалить заказ № {order.Id} от {order.DateText}?\n" +
                       $"Клиент: {order.ClientFullName}\nСумма: {order.TotalSumText}\n\n" +
                       "Товары из заказа вернутся в остатки каталога.";
        if (!Services.Dialogs.Confirm(question))
            return;

        await Services.Orders.DeleteOrderAsync(order.Id);
        await OnNavigatedToAsync();
    }
}
