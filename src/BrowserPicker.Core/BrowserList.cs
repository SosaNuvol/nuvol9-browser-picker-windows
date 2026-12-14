namespace Nuvol9.BrowserPicker.Core;

public static class BrowserList
{
    /// <summary>
    /// Merges a fresh scan into the saved list. Custom entries are kept; discovered entries are
    /// replaced by the scan, but the user's choices (display name, hidden) are carried over by id.
    /// </summary>
    public static List<BrowserEntry> Merge(IReadOnlyList<BrowserEntry> saved, IReadOnlyList<BrowserEntry> discovered)
    {
        var result = new List<BrowserEntry>();
        var savedById = saved
            .GroupBy(b => b.Id, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        foreach (var found in discovered)
        {
            if (savedById.TryGetValue(found.Id, out var old) && !old.IsCustom)
            {
                found.Hidden = old.Hidden;
                if (!string.IsNullOrWhiteSpace(old.Name))
                {
                    found.Name = old.Name;
                }
            }

            result.Add(found);
        }

        foreach (var custom in saved.Where(b => b.IsCustom))
        {
            if (!result.Any(b => string.Equals(b.Id, custom.Id, StringComparison.OrdinalIgnoreCase)))
            {
                result.Add(custom);
            }
        }

        return result;
    }
}
