using MiracleShoes.Infrastructure;
using MiracleShoes.Services;

namespace MiracleShoes.ViewModels;

/// <summary>Разделы главного окна.</summary>
public enum PageKind
{
    Catalog,
    Cart,
    Orders
}

/// <summary>Базовый класс раздела главного окна (каталог, оформление заказа, заказы).</summary>
public abstract class PageViewModelBase : ViewModelBase
{
    protected PageViewModelBase(AppServices services, string title)
    {
        Services = services;
        Title = title;
    }

    protected AppServices Services { get; }

    /// <summary>Заголовок раздела — попадает в заголовок окна.</summary>
    public string Title { get; }

    /// <summary>Вызывается при каждом открытии раздела: обновляет данные из базы.</summary>
    public abstract Task OnNavigatedToAsync();
}

/// <summary>Пункт меню слева.</summary>
public sealed class NavItemViewModel : ViewModelBase
{
    private string _title;

    public NavItemViewModel(PageKind kind, string title)
    {
        Kind = kind;
        _title = title;
    }

    public PageKind Kind { get; }

    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }
}
