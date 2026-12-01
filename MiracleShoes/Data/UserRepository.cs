using MiracleShoes.Models;
using Npgsql;

namespace MiracleShoes.Data;

/// <summary>Пользователи: вход по логину и список клиентов для заказов.</summary>
public sealed class UserRepository
{
    private const string SelectSql = """
        SELECT u.id, u.surname, u.first_name, u.patronymic, u.login, u.role_id, r.name
          FROM users u
          JOIN roles r ON r.id = u.role_id
        """;

    private readonly Database _db;

    public UserRepository(Database db) => _db = db;

    /// <summary>Поиск по логину без учёта регистра. Пароль по заданию не нужен.</summary>
    public async Task<User?> FindByLoginAsync(string login)
    {
        var users = await _db.QueryAsync<User>(SelectSql + " WHERE lower(u.login) = lower(@login)", Map,
                                               ("login", login.Trim()));
        return users.FirstOrDefault();
    }

    public Task<List<User>> GetAllAsync() =>
        _db.QueryAsync<User>(SelectSql + " ORDER BY u.surname, u.first_name, u.patronymic", Map);

    private static User Map(NpgsqlDataReader r) => new()
    {
        Id = r.GetInt32(0),
        Surname = r.GetString(1),
        FirstName = r.GetString(2),
        Patronymic = r.IsDBNull(3) ? null : r.GetString(3),
        Login = r.GetString(4),
        Role = (UserRole)r.GetInt32(5),
        RoleName = r.GetString(6)
    };
}
