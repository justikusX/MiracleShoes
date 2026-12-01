using System.Windows;
using MiracleShoes.Infrastructure;
using MiracleShoes.ViewModels;
using MiracleShoes.Views;

namespace MiracleShoes.Services;

public sealed class DialogService : IDialogService
{
    private const string Caption = "Чудо Обувь";

    public void ShowError(string message) => Show(message, MessageBoxButton.OK, MessageBoxImage.Warning);

    public void ShowInfo(string message) => Show(message, MessageBoxButton.OK, MessageBoxImage.Information);

    public bool Confirm(string message) =>
        Show(message, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    public bool ShowDialog(IDialogViewModel viewModel)
    {
        Window window;
        if (viewModel is SelectSizeViewModel)
            window = new SelectSizeWindow();
        else if (viewModel is OrderEditViewModel)
            window = new OrderEditWindow();
        else
            throw new ArgumentException("Для этой ViewModel нет окна: " + viewModel.GetType().Name);

        window.DataContext = viewModel;
        var owner = ActiveWindow();
        if (owner is not null)
        {
            window.Owner = owner;
            window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }

        void OnCloseRequested(object? sender, bool result)
        {
            if (window.IsVisible)
                window.DialogResult = result; // закрывает модальное окно
        }

        viewModel.CloseRequested += OnCloseRequested;
        try
        {
            return window.ShowDialog() == true;
        }
        finally
        {
            viewModel.CloseRequested -= OnCloseRequested;
        }
    }

    private static MessageBoxResult Show(string message, MessageBoxButton buttons, MessageBoxImage image)
    {
        var owner = ActiveWindow();
        return owner is null
            ? MessageBox.Show(message, Caption, buttons, image)
            : MessageBox.Show(owner, message, Caption, buttons, image);
    }

    private static Window? ActiveWindow()
    {
        var app = Application.Current;
        if (app is null)
            return null;

        return app.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive)
               ?? (app.MainWindow is { IsVisible: true } main ? main : null);
    }
}
