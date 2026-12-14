using System.Text;

namespace Nuvol9.BrowserPicker.Core;

/// <summary>Splits and joins argument strings the way users type them (double quotes group words).</summary>
public static class CommandLine
{
    public static List<string> Split(string? text)
    {
        var result = new List<string>();
        if (string.IsNullOrWhiteSpace(text))
        {
            return result;
        }

        var current = new StringBuilder();
        var inQuotes = false;
        var hasToken = false;
        foreach (var c in text)
        {
            if (c == '"')
            {
                inQuotes = !inQuotes;
                hasToken = true;
            }
            else if (char.IsWhiteSpace(c) && !inQuotes)
            {
                if (hasToken)
                {
                    result.Add(current.ToString());
                    current.Clear();
                    hasToken = false;
                }
            }
            else
            {
                current.Append(c);
                hasToken = true;
            }
        }

        if (hasToken)
        {
            result.Add(current.ToString());
        }

        return result;
    }

    public static string Join(IEnumerable<string> args) =>
        string.Join(' ', args.Select(a => a.Length == 0 || a.Any(char.IsWhiteSpace) ? $"\"{a}\"" : a));

    /// <summary>Gets the executable from a registry command such as "C:\x\chrome.exe" --single-argument %1.</summary>
    public static string? ExecutableFromCommand(string? command)
    {
        var parts = Split(command);
        return parts.Count == 0 ? null : parts[0];
    }
}
