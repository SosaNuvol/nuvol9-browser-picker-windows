using System.Text.RegularExpressions;

namespace Nuvol9.BrowserPicker.Core;

public static class RuleEngine
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(250);

    /// <summary>Returns the first enabled rule that matches, or null.</summary>
    public static RoutingRule? FindMatch(IEnumerable<RoutingRule> rules, Uri url, string? sourceApp)
    {
        foreach (var rule in rules)
        {
            if (rule.Enabled && IsMatch(rule, url, sourceApp))
            {
                return rule;
            }
        }

        return null;
    }

    public static bool IsMatch(RoutingRule rule, Uri url, string? sourceApp)
    {
        var pattern = rule.Pattern?.Trim() ?? "";
        if (pattern.Length == 0)
        {
            return false;
        }

        return rule.Kind switch
        {
            MatchKind.Domain => DomainMatches(url, pattern),
            MatchKind.UrlContains => url.AbsoluteUri.Contains(pattern, StringComparison.OrdinalIgnoreCase),
            MatchKind.UrlPrefix => url.AbsoluteUri.StartsWith(pattern, StringComparison.OrdinalIgnoreCase),
            MatchKind.Regex => RegexMatches(url.AbsoluteUri, pattern),
            MatchKind.SourceApp => SourceAppMatches(sourceApp, pattern),
            _ => false,
        };
    }

    /// <summary>
    /// "example.com" and "*.example.com" both match example.com and every subdomain.
    /// A pattern may list several domains separated by commas or spaces.
    /// </summary>
    public static bool DomainMatches(Uri url, string pattern)
    {
        if (url.IsFile || string.IsNullOrEmpty(url.Host))
        {
            return false;
        }

        var host = url.IdnHost.TrimEnd('.');
        foreach (var raw in pattern.Split([',', ' ', ';'], StringSplitOptions.RemoveEmptyEntries))
        {
            var domain = raw.Trim().TrimEnd('.');
            if (domain.StartsWith("*.", StringComparison.Ordinal))
            {
                domain = domain[2..];
            }

            // Allow users to paste a full URL as the pattern.
            if (domain.Contains("://", StringComparison.Ordinal) && Uri.TryCreate(domain, UriKind.Absolute, out var asUri))
            {
                domain = asUri.Host;
            }

            if (domain.Length == 0)
            {
                continue;
            }

            if (host.Equals(domain, StringComparison.OrdinalIgnoreCase)
                || host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool RegexMatches(string input, string pattern)
    {
        try
        {
            return Regex.IsMatch(input, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout);
        }
        catch (ArgumentException)
        {
            return false; // invalid pattern
        }
        catch (RegexMatchTimeoutException)
        {
            return false;
        }
    }

    public static bool SourceAppMatches(string? sourceApp, string pattern)
    {
        if (string.IsNullOrWhiteSpace(sourceApp))
        {
            return false;
        }

        var app = StripExe(sourceApp.Trim());
        foreach (var raw in pattern.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries))
        {
            if (app.Equals(StripExe(raw.Trim()), StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static string StripExe(string name) =>
        name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name[..^4] : name;

    /// <summary>Checks that a pattern is usable; returns an error message or null.</summary>
    public static string? Validate(MatchKind kind, string pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern))
        {
            return "The pattern can't be empty.";
        }

        if (kind == MatchKind.Regex)
        {
            try
            {
                _ = new Regex(pattern, RegexOptions.None, RegexTimeout);
            }
            catch (ArgumentException ex)
            {
                return "Invalid regular expression: " + ex.Message;
            }
        }

        return null;
    }
}
