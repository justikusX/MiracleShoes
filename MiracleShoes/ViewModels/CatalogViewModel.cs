using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using MiracleShoes.Infrastructure;
using MiracleShoes.Models;
using MiracleShoes.Services;

namespace MiracleShoes.ViewModels;

public enum SortMode
{
    None,
    PriceAscending,
    PriceDescending,
    NameAscending,
    QuantityDescending
}

public sealed record SortOption(string Title, SortMode Mode);

/// <summary>
/// Каталог товаров. Гость видит каталог без поиска, фильтров и сортировки;
/// остальные роли — с поиском, фильтрами, сортировкой и кнопкой «В заказ».
/// </summary>
public sealed class CatalogViewModel : PageViewModelBase
{
    public const string AllCategories = "Все категории";
    public const string AllSubcategories = "Все подкатегории";
    public const string AllManufacturers = "Все производители";
    public const string AnySize = "Любой размер";

    private readonly Cart _cart;
    private readonly Action<PageKind> _navigate;
    private List<Product> _all = new();
    private bool _loaded;
    private bool _suppressFilter;

    private string _searchText = string.Empty;
    private string _selectedCategory = AllCategories;
    private string _selectedSubcategory = AllSubcategories;
    private string _selectedManufacturer = AllManufacturers;
    private string _selectedSize = AnySize;
    private bool _onlyAvailable;
    private SortOption _selectedSort;
    private string _summary = string.Empty;
    private string? _statusMessage;

    public CatalogViewModel(AppServices services, Cart cart, Action<PageKind> navigate)
        : base(services, "Каталог")
    {
        _cart = cart;
        _navigate = navigate;

        SortOptions = new[]
        {
            new SortOption("Без сортировки", SortMode.None),
            new SortOption("Цена: по возрастанию", SortMode.PriceAscending),
            new SortOption("Цена: по убыванию", SortMode.PriceDescending),
            new SortOption("Наименование: А–Я", SortMode.NameAscending),
            new SortOption("Наличие: больше всего", SortMode.QuantityDescending)
        };
        _selectedSort = SortOptions[0];

        AddToOrderCommand = new RelayCommand(p => AddToOrder(p as Product), p => CanOrder && p is Product { InStock: true });
        ResetFiltersCommand = new RelayCommand(ResetFilters);
        GoToCartCommand = new RelayCommand(() => _navigate(PageKind.Cart));
    }

    // ---------- права ----------

    public bool CanFilter => Services.Session.CanUseFilters;

    public bool CanOrder => Services.Session.CanPlaceOrders;

    // ---------- данные ----------

    public ObservableCollection<Product> Products { get; } = new();

    public ObservableCollection<string> Categories { get; } = new();
    public ObservableCollection<string> Subcategories { get; } = new();
    public ObservableCollection<string> Manufacturers { get; } = new();
    public ObservableCollection<string> Sizes { get; } = new();
    public IReadOnlyList<SortOption> SortOptions { get; }

    public bool IsEmpty => _loaded && Products.Count == 0;

    public string Summary
    {
        get => _summary;
        private set => SetProperty(ref _summary, value);
    }

    /// <summary>Сообщение «товар добавлен в заказ».</summary>
    public string? StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetProperty(ref _statusMessage, value))
                OnPropertyChanged(nameof(HasStatus));
        }
    }

    public bool HasStatus => !string.IsNullOrEmpty(StatusMessage);

    // ---------- поиск, фильтры, сортировка ----------

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value ?? string.Empty))
                ApplyFilter();
        }
    }

    public string SelectedCategory
    {
        get => _selectedCategory;
        set => SetFilter(ref _selectedCategory, value, AllCategories);
    }

    public string SelectedSubcategory
    {
        get => _selectedSubcategory;
        set => SetFilter(ref _selectedSubcategory, value, AllSubcategories);
    }

    public string SelectedManufacturer
    {
        get => _selectedManufacturer;
        set => SetFilter(ref _selectedManufacturer, value, AllManufacturers);
    }

    public string SelectedSize
    {
        get => _selectedSize;
        set => SetFilter(ref _selectedSize, value, AnySize);
    }

    public bool OnlyAvailable
    {
        get => _onlyAvailable;
        set
        {
            if (SetProperty(ref _onlyAvailable, value))
                ApplyFilter();
        }
    }

    public SortOption SelectedSort
    {
        get => _selectedSort;
        set
        {
            if (_suppressFilter || value is null)
                return;
            if (SetProperty(ref _selectedSort, value))
                ApplyFilter();
        }
    }

    // ---------- команды ----------

    public ICommand AddToOrderCommand { get; }
    public ICommand ResetFiltersCommand { get; }
    public ICommand GoToCartCommand { get; }

    public override async Task OnNavigatedToAsync()
    {
        IsBusy = true;
        try
        {
            _all = await Services.Products.GetCatalogAsync();
        }
        finally
        {
            IsBusy = false;
        }

        _loaded = true;
        RebuildFilterLists();
        ApplyFilter();
    }

    private void SetFilter(ref string field, string? value, string allValue,
                           [CallerMemberName] string? propertyName = null)
    {
        // Пока списки перезаполняются, ComboBox может прислать null — игнорируем
        if (_suppressFilter)
            return;
        if (SetProperty(ref field, value ?? allValue, propertyName))
            ApplyFilter();
    }

    private void RebuildFilterLists()
    {
        _suppressFilter = true;
        try
        {
            Fill(Categories, AllCategories, _all.Select(p => p.Category));
            Fill(Subcategories, AllSubcategories, _all.Select(p => p.Subcategory));
            Fill(Manufacturers, AllManufacturers, _all.Select(p => p.Manufacturer).OrderBy(m => m, StringComparer.CurrentCulture));
            Fill(Sizes, AnySize, _all.SelectMany(p => p.Stock).OrderBy(s => s.Size).Select(s => s.SizeText));
        }
        finally
        {
            _suppressFilter = false;
        }

        // Восстанавливаем выбранные значения (или «Все ...», если значения больше нет)
        _selectedCategory = Categories.Contains(_selectedCategory) ? _selectedCategory : AllCategories;
        _selectedSubcategory = Subcategories.Contains(_selectedSubcategory) ? _selectedSubcategory : AllSubcategories;
        _selectedManufacturer = Manufacturers.Contains(_selectedManufacturer) ? _selectedManufacturer : AllManufacturers;
        _selectedSize = Sizes.Contains(_selectedSize) ? _selectedSize : AnySize;
        OnPropertyChanged(nameof(SelectedCategory));
        OnPropertyChanged(nameof(SelectedSubcategory));
        OnPropertyChanged(nameof(SelectedManufacturer));
        OnPropertyChanged(nameof(SelectedSize));
    }

    private static void Fill(ObservableCollection<string> target, string allValue, IEnumerable<string> values)
    {
        var items = new List<string> { allValue };
        items.AddRange(values.Where(v => !string.IsNullOrWhiteSpace(v)).Distinct());
        if (target.SequenceEqual(items))
            return; // не трогаем списки без необходимости

        target.Clear();
        foreach (var item in items)
            target.Add(item);
    }

    private void ApplyFilter()
    {
        if (_suppressFilter)
            return;

        IEnumerable<Product> query = _all;

        if (CanFilter)
        {
            var text = SearchText.Trim();
            if (text.Length > 0)
            {
                query = query.Where(p =>
                    Contains(p.Name, text) || Contains(p.Description, text) || Contains(p.Composition, text) ||
                    Contains(p.Manufacturer, text) || Contains(p.Category, text) || Contains(p.Subcategory, text));
            }

            if (SelectedCategory != AllCategories)
                query = query.Where(p => p.Category == SelectedCategory);
            if (SelectedSubcategory != AllSubcategories)
                query = query.Where(p => p.Subcategory == SelectedSubcategory);
            if (SelectedManufacturer != AllManufacturers)
                query = query.Where(p => p.Manufacturer == SelectedManufacturer);
            if (SelectedSize != AnySize)
                query = query.Where(p => p.Stock.Any(s => s.SizeText == SelectedSize && s.Quantity > 0));
            if (OnlyAvailable)
                query = query.Where(p => p.InStock);

            query = SelectedSort.Mode switch
            {
                SortMode.PriceAscending => query.OrderBy(p => p.Price),
                SortMode.PriceDescending => query.OrderByDescending(p => p.Price),
                SortMode.NameAscending => query.OrderBy(p => p.Name, StringComparer.CurrentCulture),
                SortMode.QuantityDescending => query.OrderByDescending(p => p.TotalQuantity),
                _ => query
            };
        }

        var result = query.ToList();
        Products.Clear();
        foreach (var product in result)
            Products.Add(product);

        Summary = $"Показано товаров: {result.Count} из {_all.Count}";
        OnPropertyChanged(nameof(IsEmpty));
    }

    private static bool Contains(string? source, string text) =>
        source is not null && source.Contains(text, StringComparison.CurrentCultureIgnoreCase);

    private void ResetFilters()
    {
        _searchText = string.Empty;
        _selectedCategory = AllCategories;
        _selectedSubcategory = AllSubcategories;
        _selectedManufacturer = AllManufacturers;
        _selectedSize = AnySize;
        _onlyAvailable = false;
        _selectedSort = SortOptions[0];

        OnPropertyChanged(nameof(SearchText));
        OnPropertyChanged(nameof(SelectedCategory));
        OnPropertyChanged(nameof(SelectedSubcategory));
        OnPropertyChanged(nameof(SelectedManufacturer));
        OnPropertyChanged(nameof(SelectedSize));
        OnPropertyChanged(nameof(OnlyAvailable));
        OnPropertyChanged(nameof(SelectedSort));
        ApplyFilter();
    }

    private void AddToOrder(Product? product)
    {
        if (product is null || !CanOrder)
            return;

        var dialog = new SelectSizeViewModel(product, _cart);
        if (!dialog.HasOptions)
        {
            Services.Dialogs.ShowInfo("Все доступные пары этой модели уже добавлены в заказ.");
            return;
        }

        if (!Services.Dialogs.ShowDialog(dialog) || dialog.SelectedOption is null)
            return;

        _cart.Add(product, dialog.SelectedOption.Stock, dialog.Quantity);
        StatusMessage = $"Добавлено в заказ: «{product.Name}», размер {dialog.SelectedOption.Stock.SizeText}, " +
                        $"{dialog.Quantity} шт. Всего в заказе: {_cart.TotalQuantity} шт.";
    }
}
