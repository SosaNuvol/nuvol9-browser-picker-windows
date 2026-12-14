using System.Drawing;

namespace Nuvol9.BrowserPicker;

internal static class IconCache
{
    private static readonly Dictionary<string, Image?> Cache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The browser's own icon, read from its exe.</summary>
    public static Image? For(string exePath, int size)
    {
        var key = $"{exePath}|{size}";
        if (Cache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        Image? image = null;
        try
        {
            if (File.Exists(exePath))
            {
                using var icon = Icon.ExtractAssociatedIcon(exePath);
                if (icon is not null)
                {
                    using var bmp = icon.ToBitmap();
                    image = new Bitmap(bmp, new Size(size, size));
                }
            }
        }
        catch (Exception ex) when (ex is ArgumentException or IOException)
        {
            image = null;
        }

        Cache[key] = image;
        return image;
    }
}
