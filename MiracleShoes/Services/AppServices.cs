using MiracleShoes.Data;

namespace MiracleShoes.Services;

/// <summary>Всё, что нужно ViewModel: репозитории, сессия, диалоги, окна.</summary>
public sealed class AppServices
{
    public AppServices(string connectionString, IDialogService dialogs, IWindowService windows)
    {
        var db = new Database(connectionString);
        Users = new UserRepository(db);
        Products = new ProductRepository(db);
        Orders = new OrderRepository(db);
        Session = new Session();
        Dialogs = dialogs;
        Windows = windows;
    }

    public UserRepository Users { get; }
    public ProductRepository Products { get; }
    public OrderRepository Orders { get; }
    public Session Session { get; }
    public IDialogService Dialogs { get; }
    public IWindowService Windows { get; }
}
