using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MiracleShoes.Converters;

/// <summary>
/// Имя файла изображения товара (из базы) → картинка из папки Images рядом с программой.
/// Если изображения нет — показывается заглушка picture.png из ресурсов задания.
/// </summary>
public sealed class ProductImageConverter : IValueConverter
{
    private static readonly Dictionary<string, ImageSource> Cache = new(StringComparer.OrdinalIgnoreCase);

    private static readonly Lazy<ImageSource> Placeholder =
        new(() => Load(new Uri("pack://application:,,,/Resources/picture.png", UriKind.Absolute)));

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not string fileName || string.IsNullOrWhiteSpace(fileName))
            return Placeholder.Value;

        if (Cache.TryGetValue(fileName, out var cached))
            return cached;

        var path = Path.Combine(AppContext.BaseDirectory, "Images", fileName.Trim());
        var image = File.Exists(path) ? TryLoad(new Uri(path, UriKind.Absolute)) ?? Placeholder.Value : Placeholder.Value;
        Cache[fileName] = image;
        return image;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();

    private static ImageSource? TryLoad(Uri uri)
    {
        try
        {
            return Load(uri);
        }
        catch (Exception)
        {
            return null; // повреждённый файл — покажем заглушку
        }
    }

    private static ImageSource Load(Uri uri)
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad; // файл не остаётся заблокированным
        bitmap.DecodePixelWidth = 300;                  // экономим память
        bitmap.UriSource = uri;
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }
}
