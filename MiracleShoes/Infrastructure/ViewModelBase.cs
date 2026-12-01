using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace MiracleShoes.Infrastructure;

/// <summary>
/// Базовый класс всех ViewModel: уведомляет представление об изменении свойств.
/// </summary>
public abstract class ViewModelBase : INotifyPropertyChanged
{
    private bool _isBusy;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Идёт загрузка или сохранение данных.</summary>
    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            if (SetProperty(ref _isBusy, value))
                OnBusyChanged();
        }
    }

    protected virtual void OnBusyChanged()
    {
    }

    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
