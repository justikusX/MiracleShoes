using System.Globalization;

namespace MiracleShoes.Models;

/// <summary>Единое форматирование: рубли, размеры, даты.</summary>
public static class Formatting
{
    public static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");

    /// <summary>2190 → «2 190,00 ₽» (взаиморасчёты — в рублях).</summary>
    public static string Money(decimal value) => value.ToString("N2", Russian) + " ₽";

    /// <summary>36.0 → «36», 36.5 → «36.5».</summary>
    public static string Size(decimal size) => size.ToString("0.#", CultureInfo.InvariantCulture);

    public static string Date(DateTime date) => date.ToString("dd.MM.yyyy", Russian);
}
