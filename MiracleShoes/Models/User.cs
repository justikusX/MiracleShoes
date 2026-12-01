namespace MiracleShoes.Models;

/// <summary>Пользователь системы (таблица users).</summary>
public sealed class User
{
    public int Id { get; init; }
    public string Surname { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string? Patronymic { get; init; }
    public string Login { get; init; } = string.Empty;
    public UserRole Role { get; init; }
    public string RoleName { get; init; } = string.Empty;

    /// <summary>Фамилия Имя Отчество.</summary>
    public string FullName =>
        string.Join(" ", new[] { Surname, FirstName, Patronymic }.Where(part => !string.IsNullOrWhiteSpace(part)));

    public override string ToString() => FullName;
}
