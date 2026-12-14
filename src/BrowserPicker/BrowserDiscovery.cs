using System.Text.Json;
using Microsoft.Win32;
using Nuvol9.BrowserPicker.Core;

namespace Nuvol9.BrowserPicker;

/// <summary>
/// Finds installed browsers the same way Windows does: every browser registers itself under
/// SOFTWARE\Clients\StartMenuInternet. Chromium and Firefox profiles are added as separate entries.
/// Only reads the registry and local profile files; nothing is sent anywhere.
/// </summary>
internal static class BrowserDiscovery
{
    public static List<BrowserEntry> Discover()
    {
        var found = new List<BrowserEntry>();
        ScanStartMenuInternet(Registry.CurrentUser, @"SOFTWARE\Clients\StartMenuInternet", found);
        ScanStartMenuInternet(Registry.LocalMachine, @"SOFTWARE\Clients\StartMenuInternet", found);
        ScanStartMenuInternet(Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Clients\StartMenuInternet", found);

        var withProfiles = new List<BrowserEntry>();
        foreach (var browser in found)
        {
            var profiles = FindProfiles(browser);
            if (profiles.Count > 1)
            {
                withProfiles.AddRange(profiles);
            }
            else
            {
                withProfiles.Add(browser);
            }
        }

        return withProfiles;
    }

    private static void ScanStartMenuInternet(RegistryKey root, string path, List<BrowserEntry> found)
    {
        using var clients = root.OpenSubKey(path);
        if (clients is null)
        {
            return;
        }

        foreach (var keyName in clients.GetSubKeyNames())
        {
            if (keyName.Equals(AppInfo.RegistryAppKey, StringComparison.OrdinalIgnoreCase))
            {
                continue; // never offer ourselves, that would loop forever
            }

            using var key = clients.OpenSubKey(keyName);
            if (key is null)
            {
                continue;
            }

            using var commandKey = key.OpenSubKey(@"shell\open\command");
            var exe = CommandLine.ExecutableFromCommand(commandKey?.GetValue(null) as string);
            if (string.IsNullOrWhiteSpace(exe) || !File.Exists(exe))
            {
                continue;
            }

            exe = Path.GetFullPath(exe);
            if (string.Equals(exe, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase)
                || found.Any(b => string.Equals(b.ExecutablePath, exe, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var name = key.GetValue(null) as string;
            using (var caps = key.OpenSubKey("Capabilities"))
            {
                if (caps?.GetValue("ApplicationName") is string appName && !string.IsNullOrWhiteSpace(appName))
                {
                    name = NativeMethods.ResolveIndirectString(appName);
                }
            }

            found.Add(new BrowserEntry
            {
                Id = keyName.ToLowerInvariant(),
                Name = string.IsNullOrWhiteSpace(name) ? keyName : name,
                ExecutablePath = exe,
            });
        }
    }

    private static List<BrowserEntry> FindProfiles(BrowserEntry browser)
    {
        var exeName = Path.GetFileName(browser.ExecutablePath).ToLowerInvariant();
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

        string? chromiumUserData = exeName switch
        {
            "chrome.exe" => Path.Combine(local, "Google", "Chrome", "User Data"),
            "msedge.exe" => Path.Combine(local, "Microsoft", "Edge", "User Data"),
            "brave.exe" => Path.Combine(local, "BraveSoftware", "Brave-Browser", "User Data"),
            "vivaldi.exe" => Path.Combine(local, "Vivaldi", "User Data"),
            _ => null,
        };

        if (chromiumUserData is not null)
        {
            return ChromiumProfiles(browser, chromiumUserData);
        }

        if (exeName == "firefox.exe")
        {
            return FirefoxProfiles(browser, Path.Combine(roaming, "Mozilla", "Firefox", "profiles.ini"));
        }

        return [];
    }

    /// <summary>Reads profile names from Chromium's "Local State" file (profile.info_cache).</summary>
    private static List<BrowserEntry> ChromiumProfiles(BrowserEntry browser, string userDataDir)
    {
        var result = new List<BrowserEntry>();
        var localState = Path.Combine(userDataDir, "Local State");
        if (!File.Exists(localState))
        {
            return result;
        }

        try
        {
            using var stream = new FileStream(localState, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var doc = JsonDocument.Parse(stream);
            if (!doc.RootElement.TryGetProperty("profile", out var profile)
                || !profile.TryGetProperty("info_cache", out var cache)
                || cache.ValueKind != JsonValueKind.Object)
            {
                return result;
            }

            foreach (var entry in cache.EnumerateObject())
            {
                var profileName = entry.Value.TryGetProperty("name", out var n) ? n.GetString() : null;
                result.Add(new BrowserEntry
                {
                    Id = $"{browser.Id}|{entry.Name}",
                    Name = $"{browser.Name} ({profileName ?? entry.Name})",
                    ExecutablePath = browser.ExecutablePath,
                    Arguments = [$"--profile-directory={entry.Name}"],
                });
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            result.Clear();
        }

        return result.OrderBy(b => b.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    /// <summary>Reads [ProfileN] Name= entries from Firefox's profiles.ini.</summary>
    private static List<BrowserEntry> FirefoxProfiles(BrowserEntry browser, string profilesIni)
    {
        var result = new List<BrowserEntry>();
        if (!File.Exists(profilesIni))
        {
            return result;
        }

        try
        {
            var inProfile = false;
            foreach (var rawLine in File.ReadLines(profilesIni))
            {
                var line = rawLine.Trim();
                if (line.StartsWith('['))
                {
                    inProfile = line.StartsWith("[Profile", StringComparison.OrdinalIgnoreCase);
                    continue;
                }

                if (inProfile && line.StartsWith("Name=", StringComparison.OrdinalIgnoreCase))
                {
                    var name = line["Name=".Length..].Trim();
                    if (name.Length > 0)
                    {
                        result.Add(new BrowserEntry
                        {
                            Id = $"{browser.Id}|{name}",
                            Name = $"{browser.Name} ({name})",
                            ExecutablePath = browser.ExecutablePath,
                            Arguments = ["-P", name],
                        });
                    }
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            result.Clear();
        }

        return result;
    }
}
