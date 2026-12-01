using MiracleShoes.Models;

namespace MiracleShoes.Services;

/// <summary>
/// Текущий пользователь и права его роли.
/// Здесь в одном месте описано, кому что разрешено.
/// </summary>
public sealed class Session
{
    public User? CurrentUser { get; private set; }

    public UserRole Role => CurrentUser?.Role ?? UserRole.Guest;

    public bool IsGuest => CurrentUser is null;

    /// <summary>Поиск, фильтрация и сортировка каталога — все, кроме гостя.</summary>
    public bool CanUseFilters => !IsGuest;

    /// <summary>Оформление заказов (добавить/удалить позицию, изменить количество) — все, кроме гостя.</summary>
    public bool CanPlaceOrders => !IsGuest;

    /// <summary>Просмотр заказов и их состава, добавление и удаление заказов — менеджер и администратор.</summary>
    public bool CanManageOrders => Role is UserRole.Manager or UserRole.Administrator;

    /// <summary>Редактирование заказа — только администратор.</summary>
    public bool CanEditOrders => Role == UserRole.Administrator;

    public void SignIn(User user) => CurrentUser = user;

    public void SignOut() => CurrentUser = null;
}
