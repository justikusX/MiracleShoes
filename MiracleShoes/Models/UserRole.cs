namespace MiracleShoes.Models;

/// <summary>
/// Роли пользователей. Числа совпадают с roles.id в базе данных.
/// Гость (неавторизованный пользователь) в базе не хранится.
/// </summary>
public enum UserRole
{
    Guest = 0,
    Administrator = 1,
    Manager = 2,
    Client = 3
}
