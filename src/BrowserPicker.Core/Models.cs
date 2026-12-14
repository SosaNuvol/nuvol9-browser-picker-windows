using System.Text.Json.Serialization;

namespace Nuvol9.BrowserPicker.Core;

/// <summary>Everything the app remembers. Stored as JSON in the user's AppData folder.</summary>
public sealed class AppConfig
{
    public int Version { get; set; } = 1;

    /// <summary>Browsers (and browser profiles) that links can be sent to.</summary>
    public List<BrowserEntry> Browsers { get; set; } = [];

    /// <summary>Rules are checked top to bottom; the first enabled match wins.</summary>
    public List<RoutingRule> Rules { get; set; } = [];

    /// <summary>Browser used when no rule matches. Null means "show the picker".</summary>
    public string? FallbackBrowserId { get; set; }

    /// <summary>
    /// When true, Outlook "Safe Links" wrappers are removed and the real target is opened.
    /// Rules always match against the real target either way.
    /// </summary>
    public bool UnwrapSafeLinks { get; set; }

    public BrowserEntry? FindBrowser(string? id) =>
        id is null ? null : Browsers.FirstOrDefault(b => string.Equals(b.Id, id, StringComparison.OrdinalIgnoreCase));
}

public sealed class BrowserEntry
{
    /// <summary>Stable id. Discovered browsers use the registry key name (plus "|profile" for profiles).</summary>
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Name { get; set; } = "";

    public string ExecutablePath { get; set; } = "";

    /// <summary>Extra arguments placed before the URL, e.g. --profile-directory=Default or --incognito.</summary>
    public List<string> Arguments { get; set; } = [];

    /// <summary>Hidden browsers are not shown in the picker but still work for rules.</summary>
    public bool Hidden { get; set; }

    /// <summary>True when the user added this entry by hand (rescans never remove it).</summary>
    public bool IsCustom { get; set; }

    public override string ToString() => Name;
}

[JsonConverter(typeof(JsonStringEnumConverter<MatchKind>))]
public enum MatchKind
{
    /// <summary>Host equals the pattern or is a subdomain of it ("example.com" matches "www.example.com").</summary>
    Domain,

    /// <summary>The full URL contains the pattern (case-insensitive).</summary>
    UrlContains,

    /// <summary>The full URL starts with the pattern (case-insensitive).</summary>
    UrlPrefix,

    /// <summary>.NET regular expression tested against the full URL (case-insensitive).</summary>
    Regex,

    /// <summary>Name of the app that opened the link, e.g. "outlook" or "teams.exe". Best effort.</summary>
    SourceApp,
}

public sealed class RoutingRule
{
    public bool Enabled { get; set; } = true;

    public MatchKind Kind { get; set; } = MatchKind.Domain;

    public string Pattern { get; set; } = "";

    public string BrowserId { get; set; } = "";

    public string? Comment { get; set; }
}
