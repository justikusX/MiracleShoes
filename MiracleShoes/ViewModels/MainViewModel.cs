using System.Collections.ObjectModel;
using System.Windows.Input;
using MiracleShoes.Data;
using MiracleShoes.Infrastructure;
using MiracleShoes.Services;

namespace MiracleShoes.ViewModels;

/// <summary>
/// Главное окно: шапка с логотипом и пользователем, меню слева и текущий раздел.
/// Набор разделов зависит от роли:
///   гость — каталог;
///   авторизованный пользователь — каталог, оформление заказа;
///   менеджер и администратор — каталог, оформление заказа, заказы.
/// </summary>
public sealed class MainViewModel : ViewModelBase
{
    private const string CartTitle = "Оформление заказа";

    private readonly AppServices _services;
    private readonly Cart _cart = new();
    private readonly CatalogViewModel _catalog;
    private readonly CartViewModel? _cartPage;
    private readonly OrdersViewModel? _orders;
    private readonly NavItemViewModel? _cartNavItem;
    private NavItemViewModel? _selectedNavItem;
    private PageViewModelBase? _currentPage;

    public MainViewModel(AppServices services)
    {
        _services = services;
        var session = services.Session;

        UserDisplay = session.CurrentUser?.FullName ?? "Гость";
        RoleDisplay = session.CurrentUser?.RoleName ?? "Неавторизованный пользователь";
        AuthButtonText = session.IsGuest ? "Войти" : "Выйти";

        _catalog = new CatalogViewModel(services, _cart, Navigate);
        NavItems.Add(new NavItemViewModel(PageKind.Catalog, "Каталог"));

        if (session.CanPlaceOrders)
        {
            _cartPage = new CartViewModel(services, _cart, Navigate);
            _cartNavItem = new NavItemViewModel(PageKind.Cart, CartTitle);
            NavItems.Add(_cartNavItem);
            _cart.Changed += (_, _) => UpdateCartTitle();
        }

        if (session.CanManageOrders)
        {
            _orders = new OrdersViewModel(services, Navigate);
            NavItems.Add(new NavItemViewModel(PageKind.Orders, "Заказы"));
        }

        AuthCommand = new RelayCommand(SwitchUser);
        SelectedNavItem = NavItems[0];
    }

    public ObservableCollection<NavItemViewModel> NavItems { get; } = new();

    public NavItemViewModel? SelectedNavItem
    {
        get => _selectedNavItem;
        set
        {
            if (SetProperty(ref _selectedNavItem, value) && value is not null)
                _ = ShowPageAsync(value.Kind);
        }
    }

    public PageViewModelBase? CurrentPage
    {
        get => _currentPage;
        private set
        {
            if (SetProperty(ref _currentPage, value))
                OnPropertyChanged(nameof(WindowTitle));
        }
    }

    public string WindowTitle => "Чудо Обувь — " + (CurrentPage?.Title ?? "Каталог");

    public string UserDisplay { get; }

    public string RoleDisplay { get; }

    public string AuthButtonText { get; }

    public ICommand AuthCommand { get; }

    /// <summary>Переход в раздел (из кнопок внутри разделов).</summary>
    public void Navigate(PageKind kind)
    {
        var item = NavItems.FirstOrDefault(n => n.Kind == kind);
        if (item is null)
            return;

        if (ReferenceEquals(item, _selectedNavItem))
            _ = ShowPageAsync(kind); // уже открыт — просто обновить данные
        else
            SelectedNavItem = item;
    }

    private async Task ShowPageAsync(PageKind kind)
    {
        PageViewModelBase page = kind switch
        {
            PageKind.Cart when _cartPage is not null => _cartPage,
            PageKind.Orders when _orders is not null => _orders,
            _ => _catalog
        };

        CurrentPage = page;
        try
        {
            await page.OnNavigatedToAsync();
        }
        catch (Exception ex)
        {
            _services.Dialogs.ShowError(DbErrors.ToUserMessage(ex));
        }
    }

    private void UpdateCartTitle()
    {
        if (_cartNavItem is null)
            return;

        var count = _cart.TotalQuantity;
        _cartNavItem.Title = count == 0 ? CartTitle : $"{CartTitle} ({count})";
    }

    private void SwitchUser()
    {
        if (_cart.Lines.Count > 0 &&
            !_services.Dialogs.Confirm("Неоформленный заказ будет очищен. Выйти из учётной записи?"))
        {
            return;
        }

        _cart.Clear();
        _services.Session.SignOut();
        _services.Windows.ShowLogin();
    }
}
