namespace Nuvol9.BrowserPicker.Core;

public static class UrlHelper
{
    private static readonly string[] LocalFileExtensions = [".htm", ".html", ".xhtml", ".shtml", ".mht", ".mhtml", ".svg", ".pdf"];

    /// <summary>
    /// Turns the command-line argument Windows passed us into a URL we are willing to open.
    /// Only http, https and local files with web-page extensions are accepted, so the app can
    /// never be used to launch arbitrary programs or exotic protocols.
    /// </summary>
    public static bool TryParseIncoming(string? argument, out Uri? uri)
    {
        uri = null;
        if (string.IsNullOrWhiteSpace(argument))
        {
            return false;
        }

        var text = argument.Trim().Trim('"');

        // Windows passes a plain path for file associations (.html).
        if (System.IO.Path.IsPathFullyQualified(text) && !text.Contains("://", StringComparison.Ordinal))
        {
            return TryCreateFileUri(text, out uri);
        }

        if (!Uri.TryCreate(text, UriKind.Absolute, out var parsed))
        {
            return false;
        }

        if (parsed.Scheme == Uri.UriSchemeHttp || parsed.Scheme == Uri.UriSchemeHttps)
        {
            if (string.IsNullOrEmpty(parsed.Host))
            {
                return false;
            }

            uri = parsed;
            return true;
        }

        if (parsed.IsFile)
        {
            return TryCreateFileUri(parsed.LocalPath, out uri);
        }

        return false;
    }

    private static bool TryCreateFileUri(string path, out Uri? uri)
    {
        uri = null;
        var ext = System.IO.Path.GetExtension(path);
        if (!LocalFileExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!Uri.TryCreate(path, UriKind.Absolute, out var parsed) || !parsed.IsFile)
        {
            return false;
        }

        uri = parsed;
        return true;
    }

    /// <summary>
    /// Outlook / Microsoft Defender "Safe Links" wrap every link like
    /// https://xxx.safelinks.protection.outlook.com/?url=https%3A%2F%2Freal.site%2F...
    /// Returns the real target, or the original URL if it is not a Safe Link.
    /// </summary>
    public static Uri UnwrapSafeLinks(Uri uri)
    {
        if (!uri.IsAbsoluteUri || uri.IsFile)
        {
            return uri;
        }

        var host = uri.Host;
        var isSafeLink = host.EndsWith(".safelinks.protection.outlook.com", StringComparison.OrdinalIgnoreCase)
            || host.Equals("safelinks.protection.outlook.com", StringComparison.OrdinalIgnoreCase)
            || host.EndsWith(".safelinks.protection.office365.us", StringComparison.OrdinalIgnoreCase);
        if (!isSafeLink)
        {
            return uri;
        }

        var target = GetQueryValue(uri, "url");
        if (target is not null
            && Uri.TryCreate(target, UriKind.Absolute, out var inner)
            && (inner.Scheme == Uri.UriSchemeHttp || inner.Scheme == Uri.UriSchemeHttps))
        {
            return inner;
        }

        return uri;
    }

    public static string? GetQueryValue(Uri uri, string name)
    {
        var query = uri.Query;
        if (string.IsNullOrEmpty(query))
        {
            return null;
        }

        foreach (var part in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var eq = part.IndexOf('=');
            var key = eq < 0 ? part : part[..eq];
            if (string.Equals(Uri.UnescapeDataString(key), name, StringComparison.OrdinalIgnoreCase))
            {
                var value = eq < 0 ? "" : part[(eq + 1)..];
                return Uri.UnescapeDataString(value.Replace('+', ' '));
            }
        }

        return null;
    }

    /// <summary>The string handed to the browser.</summary>
    public static string ToLaunchArgument(Uri uri) => uri.IsFile ? uri.LocalPath : uri.AbsoluteUri;
}
