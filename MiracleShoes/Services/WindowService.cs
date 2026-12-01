using System.Windows;
using MiracleShoes.ViewModels;
using MiracleShoes.Views;

namespace MiracleShoes.Services;

/// <summary>Открывает окно входа или главное окно и закрывает предыдущее.</summary>
public sealed class WindowService : IWindowService
{
    private AppServices? _services;
    private Window? _current;

    public void Attach(AppServices services) => _services = services;

    public void ShowLogin() => Switch(new LoginWindow { DataContext = new LoginViewModel(Services) });

    public void ShowMain() => Switch(new MainWindow { DataContext = new MainViewModel(Services) });

    private AppServices Services =>
        _services ?? throw new InvalidOperationException("WindowService не инициализирован.");

    private void Switch(Window next)
    {
        var previous = _current;
        _current = next;
        Application.Current.MainWindow = next;
        next.Show();
        previous?.Close();
    }
}
