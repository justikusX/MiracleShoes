using Npgsql;

namespace MiracleShoes.Data;

/// <summary>
/// Подключение к PostgreSQL и общие методы выполнения запросов.
/// Все запросы параметризованные: введённый пользователем текст никогда
/// не подставляется в SQL (защита от SQL-инъекций).
/// </summary>
public sealed class Database
{
    private readonly NpgsqlDataSource _dataSource;

    public Database(string connectionString)
    {
        _dataSource = NpgsqlDataSource.Create(connectionString);
    }

    /// <summary>SELECT, возвращающий список объектов.</summary>
    public async Task<List<T>> QueryAsync<T>(string sql, Func<NpgsqlDataReader, T> map,
                                             params (string Name, object? Value)[] parameters)
    {
        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = CreateCommand(connection, null, sql, parameters);
        await using var reader = await command.ExecuteReaderAsync();

        var result = new List<T>();
        while (await reader.ReadAsync())
            result.Add(map(reader));
        return result;
    }

    /// <summary>INSERT / UPDATE / DELETE. Возвращает число затронутых строк.</summary>
    public async Task<int> ExecuteAsync(string sql, params (string Name, object? Value)[] parameters)
    {
        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var command = CreateCommand(connection, null, sql, parameters);
        return await command.ExecuteNonQueryAsync();
    }

    /// <summary>
    /// Несколько команд в одной транзакции: либо выполняются все, либо ни одна
    /// (например, если какого-то размера не хватило на складе).
    /// </summary>
    public async Task<T> InTransactionAsync<T>(Func<NpgsqlConnection, NpgsqlTransaction, Task<T>> work)
    {
        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var result = await work(connection, transaction);
        await transaction.CommitAsync();
        return result;
    }

    public static NpgsqlCommand CreateCommand(NpgsqlConnection connection, NpgsqlTransaction? transaction,
                                              string sql, params (string Name, object? Value)[] parameters)
    {
        var command = new NpgsqlCommand(sql, connection, transaction);
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return command;
    }
}
