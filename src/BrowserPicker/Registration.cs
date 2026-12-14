using System.Diagnostics;
using Microsoft.Win32;

namespace Nuvol9.BrowserPicker;

/// <summary>
/// Registers the app as a web browser for the current user only (HKEY_CURRENT_USER, no admin rights).
/// Windows then lists it under Settings &gt; Apps &gt; Default apps, where the user picks it.
/// Windows does not let apps make themselves the default; that last click is always the user's.
/// </summary>
internal static class Registration
{
    private const string ClassesPath = @"Software\Classes";
    private static readonly string StartMenuPath = $@"Software\Clients\StartMenuInternet\{AppInfo.RegistryAppKey}";
    private const string RegisteredAppsPath = @"Software\RegisteredApplications";
    private static readonly string[] FileExtensions = [".htm", ".html", ".xhtml", ".shtml"];

    public static void Register()
    {
        var exe = AppInfo.ExecutablePath;
        var icon = $"\"{exe}\",0";
        var openUrlCommand = $"\"{exe}\" \"%1\"";

        WriteProgId(AppInfo.UrlProgId, $"{AppInfo.DisplayName} URL", icon, openUrlCommand, isUrl: true);
        WriteProgId(AppInfo.HtmlProgId, $"{AppInfo.DisplayName} HTML Document", icon, openUrlCommand, isUrl: false);

        using (var app = Registry.CurrentUser.CreateSubKey(StartMenuPath))
        {
            app.SetValue(null, AppInfo.DisplayName);
            using (var defaultIcon = app.CreateSubKey("DefaultIcon"))
            {
                defaultIcon.SetValue(null, icon);
            }

            // Opening the "browser" itself (e.g. from the Start menu) shows the settings window.
            using (var command = app.CreateSubKey(@"shell\open\command"))
            {
                command.SetValue(null, $"\"{exe}\"");
            }

            using var caps = app.CreateSubKey("Capabilities");
            caps.SetValue("ApplicationName", AppInfo.DisplayName);
            caps.SetValue("ApplicationDescription", "Opens each link in the browser you choose, by rules you control.");
            caps.SetValue("ApplicationIcon", icon);

            using (var startMenu = caps.CreateSubKey("StartMenu"))
            {
                startMenu.SetValue("StartMenuInternet", AppInfo.RegistryAppKey);
            }

            using (var urls = caps.CreateSubKey("URLAssociations"))
            {
                urls.SetValue("http", AppInfo.UrlProgId);
                urls.SetValue("https", AppInfo.UrlProgId);
            }

            using var files = caps.CreateSubKey("FileAssociations");
            foreach (var ext in FileExtensions)
            {
                files.SetValue(ext, AppInfo.HtmlProgId);
            }
        }

        using (var registered = Registry.CurrentUser.CreateSubKey(RegisteredAppsPath))
        {
            registered.SetValue(AppInfo.RegistryAppKey, $@"{StartMenuPath}\Capabilities");
        }

        foreach (var ext in FileExtensions)
        {
            using var openWith = Registry.CurrentUser.CreateSubKey($@"{ClassesPath}\{ext}\OpenWithProgids");
            openWith.SetValue(AppInfo.HtmlProgId, Array.Empty<byte>(), RegistryValueKind.None);
        }

        NotifyShell();
    }

    public static void Unregister()
    {
        var hkcu = Registry.CurrentUser;
        hkcu.DeleteSubKeyTree($@"{ClassesPath}\{AppInfo.UrlProgId}", throwOnMissingSubKey: false);
        hkcu.DeleteSubKeyTree($@"{ClassesPath}\{AppInfo.HtmlProgId}", throwOnMissingSubKey: false);
        hkcu.DeleteSubKeyTree(StartMenuPath, throwOnMissingSubKey: false);

        using (var registered = hkcu.OpenSubKey(RegisteredAppsPath, writable: true))
        {
            registered?.DeleteValue(AppInfo.RegistryAppKey, throwOnMissingValue: false);
        }

        foreach (var ext in FileExtensions)
        {
            using var openWith = hkcu.OpenSubKey($@"{ClassesPath}\{ext}\OpenWithProgids", writable: true);
            openWith?.DeleteValue(AppInfo.HtmlProgId, throwOnMissingValue: false);
        }

        NotifyShell();
    }

    /// <summary>True when the registry points at this copy of the exe.</summary>
    public static bool IsRegistered()
    {
        using var command = Registry.CurrentUser.OpenSubKey($@"{ClassesPath}\{AppInfo.UrlProgId}\shell\open\command");
        var value = command?.GetValue(null) as string;
        return value is not null && value.Contains(AppInfo.ExecutablePath, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>True when https links currently go to this app (the user picked it in Settings).</summary>
    public static bool IsDefaultBrowser()
    {
        const string basePath = @"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\https";

        // Newer Windows 11 builds keep the choice in UserChoiceLatest (sometimes under a ProgId subkey).
        foreach (var path in new[] { $@"{basePath}\UserChoiceLatest\ProgId", $@"{basePath}\UserChoiceLatest", $@"{basePath}\UserChoice" })
        {
            using var key = Registry.CurrentUser.OpenSubKey(path);
            if (key?.GetValue("ProgId") is string progId && progId.Length > 0)
            {
                return progId.Equals(AppInfo.UrlProgId, StringComparison.OrdinalIgnoreCase);
            }
        }

        return false;
    }

    /// <summary>Opens Settings at this app's Default apps page (falls back to the general page).</summary>
    public static void OpenDefaultAppsSettings()
    {
        try
        {
            Process.Start(new ProcessStartInfo($"ms-settings:defaultapps?registeredAppUser={AppInfo.RegistryAppKey}") { UseShellExecute = true });
        }
        catch (System.ComponentModel.Win32Exception)
        {
            Process.Start(new ProcessStartInfo("ms-settings:defaultapps") { UseShellExecute = true });
        }
    }

    private static void WriteProgId(string progId, string friendlyName, string icon, string command, bool isUrl)
    {
        using var key = Registry.CurrentUser.CreateSubKey($@"{ClassesPath}\{progId}");
        key.SetValue(null, friendlyName);
        key.SetValue("FriendlyTypeName", friendlyName);
        if (isUrl)
        {
            key.SetValue("URL Protocol", "");
        }

        using (var defaultIcon = key.CreateSubKey("DefaultIcon"))
        {
            defaultIcon.SetValue(null, icon);
        }

        using (var app = key.CreateSubKey("Application"))
        {
            app.SetValue("ApplicationName", AppInfo.DisplayName);
            app.SetValue("ApplicationIcon", icon);
        }

        using var cmd = key.CreateSubKey(@"shell\open\command");
        cmd.SetValue(null, command);
    }

    private static void NotifyShell() =>
        NativeMethods.SHChangeNotify(NativeMethods.SHCNE_ASSOCCHANGED, NativeMethods.SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero);
}
