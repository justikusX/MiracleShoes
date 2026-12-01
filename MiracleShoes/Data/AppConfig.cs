using System.IO;
using System.Text.Json;

namespace MiracleShoes.Data;

/// <summary>Читает строку подключения из appsettings.json (лежит рядом с exe).</summary>
public static class AppConfig
{
    public static string LoadConnectionString()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(path))
            throw new FileNotFoundException("Не найден файл настроек appsettings.json рядом с программой.", path);

        using var stream = File.OpenRead(path);
        using var document = JsonDocument.Parse(stream);

        if (document.RootElement.TryGetProperty("ConnectionStrings", out var section)
            && section.TryGetProperty("Default", out var value)
            && value.GetString() is { Length: > 0 } connectionString)
        {
            return connectionString;
        }

        throw new InvalidOperationException("В appsettings.json не задана строка подключения ConnectionStrings:Default.");
    }
}
