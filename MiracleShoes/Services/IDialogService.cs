using MiracleShoes.Infrastructure;

namespace MiracleShoes.Services;

/// <summary>
/// Сообщения и модальные окна. ViewModel вызывает эти методы и не знает
/// о классах окон — так соблюдается MVVM.
/// </summary>
public interface IDialogService
{
    void ShowError(string message);

    void ShowInfo(string message);

    bool Confirm(string message);

    /// <summary>Открывает окно для ViewModel. true — пользователь нажал «Сохранить/Добавить».</summary>
    bool ShowDialog(IDialogViewModel viewModel);
}

/// <summary>Переключение между окном входа и главным окном.</summary>
public interface IWindowService
{
    void ShowLogin();

    void ShowMain();
}
