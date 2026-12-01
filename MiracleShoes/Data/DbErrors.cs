using Npgsql;

namespace MiracleShoes.Data;

/// <summary>Переводит ошибки PostgreSQL в понятные пользователю сообщения.</summary>
public static class DbErrors
{
    public static string ToUserMessage(Exception ex) => ex switch
    {
        // Сообщения триггера учёта остатков (RAISE EXCEPTION) — уже на русском
        PostgresException { SqlState: PostgresErrorCodes.RaiseException } pg => pg.MessageText,

        PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } =>
            "Такая запись уже существует (нарушено ограничение уникальности).",

        PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation } =>
            "Операция невозможна: запись связана с другими данными.",

        PostgresException { SqlState: PostgresErrorCodes.CheckViolation } pg =>
            $"Значение не прошло проверку в базе данных (ограничение {pg.ConstraintName}).",

        PostgresException { SqlState: PostgresErrorCodes.NotNullViolation } pg =>
            $"Не заполнено обязательное поле: {pg.ColumnName}.",

        PostgresException { SqlState: PostgresErrorCodes.InsufficientPrivilege } =>
            "Недостаточно прав в базе данных. Выполните скрипт Database/03_security.sql.",

        PostgresException { SqlState: PostgresErrorCodes.InvalidPassword } =>
            "Не удалось войти в PostgreSQL: неверный логин или пароль в appsettings.json. " +
            "Проверьте, что выполнен скрипт Database/03_security.sql.",

        PostgresException { SqlState: PostgresErrorCodes.InvalidCatalogName } =>
            "База данных miracle_shoes не найдена. Создайте её в DBeaver и выполните скрипты из папки Database.",

        PostgresException { SqlState: PostgresErrorCodes.UndefinedTable } =>
            "В базе нет нужных таблиц. Выполните скрипты Database/01_schema.sql, 02_data.sql, 03_security.sql.",

        PostgresException pg => "Ошибка базы данных: " + pg.MessageText,

        NpgsqlException =>
            "Нет связи с сервером PostgreSQL. Проверьте, что сервер запущен и строка " +
            "подключения в appsettings.json верна.\n\n" + ex.Message,

        _ => ex.Message
    };
}
