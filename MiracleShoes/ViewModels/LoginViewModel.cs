using System.Windows.Input;
using MiracleShoes.Infrastructure;
using MiracleShoes.Services;

namespace MiracleShoes.ViewModels;

/// <summary>Вход только по логину из списка пользователей; пароль не требуется.</summary>
public sealed class LoginViewModel : ViewModelBase
{
    private readonly AppServices _services;
    private string _login = string.Empty;
    private string? _errorMessage;

    public LoginViewModel(AppServices services)
    {
        _services = services;
        LoginCommand = new AsyncRelayCommand(LoginAsync, () => !string.IsNullOrWhiteSpace(Login) && !IsBusy);
        GuestCommand = new RelayCommand(EnterAsGuest, () => !IsBusy);
    }

    public string Login
    {
        get => _login;
        set
        {
            if (SetProperty(ref _login, value))
                ErrorMessage = null;
        }
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value))
                OnPropertyChanged(nameof(HasError));
        }
    }

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    public ICommand LoginCommand { get; }

    public ICommand GuestCommand { get; }

    private async Task LoginAsync()
    {
        IsBusy = true;
        try
        {
            var user = await _services.Users.FindByLoginAsync(Login);
            if (user is null)
            {
                ErrorMessage = "Пользователь с таким логином не найден. Проверьте логин или войдите как гость.";
                return;
            }

            _services.Session.SignIn(user);
        }
        finally
        {
            IsBusy = false;
        }

        _services.Windows.ShowMain();
    }

    private void EnterAsGuest()
    {
        _services.Session.SignOut();
        _services.Windows.ShowMain();
    }
}
