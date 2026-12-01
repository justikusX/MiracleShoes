namespace MiracleShoes.Infrastructure;

/// <summary>
/// ViewModel модального окна. Когда работа закончена, ViewModel просит закрыть окно:
/// true — «Сохранить/ОК», false — «Отмена». Само окно ViewModel не знает.
/// </summary>
public interface IDialogViewModel
{
    event EventHandler<bool>? CloseRequested;
}
