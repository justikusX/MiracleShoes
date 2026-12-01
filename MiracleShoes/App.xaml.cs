using System.Globalization;
using System.Threading;
using System.Windows;
using System.Windows.Markup;
using MiracleShoes.Data;
using MiracleShoes.Infrastructure;
using MiracleShoes.Services;

namespace MiracleShoes;

/// <summary>
/// Точка входа: настройка русской культуры, создание сервисов и окна входа.
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Даты «дд.мм.гггг», рубли «2 190,00 ₽» — во всём приложении
        var culture = new CultureInfo("ru-RU");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        Thread.CurrentThread.CurrentCulture = culture;
        Thread.CurrentThread.CurrentUICulture = culture;
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(culture.IetfLanguageTag)));

        var dialogs = new DialogService();

        // Любая ошибка (в том числе базы данных) — понятным сообщением, без падения программы
        AsyncRelayCommand.ErrorHandler = ex => dialogs.ShowError(DbErrors.ToUserMessage(ex));
        DispatcherUnhandledException += (_, args) =>
        {
            dialogs.ShowError("Непредвиденная ошибка: " + DbErrors.ToUserMessage(args.Exception));
            args.Handled = true;
        };

        string connectionString;
        try
        {
            connectionString = AppConfig.LoadConnectionString();
        }
        catch (Exception ex)
        {
            dialogs.ShowError("Не удалось запустить приложение:\n" + ex.Message);
            Shutdown();
            return;
        }

        var windows = new WindowService();
        var services = new AppServices(connectionString, dialogs, windows);
        windows.Attach(services);
        windows.ShowLogin();
    }
}
