namespace Nuvol9.BrowserPicker;

internal static class AppInfo
{
    public const string DisplayName = "Nuvol9 Browser Picker";

    /// <summary>Key name under StartMenuInternet and the value name under RegisteredApplications.</summary>
    public const string RegistryAppKey = "Nuvol9BrowserPicker";

    public const string UrlProgId = "Nuvol9BrowserPicker.Url";

    public const string HtmlProgId = "Nuvol9BrowserPicker.Html";

    public static string ExecutablePath =>
        Environment.ProcessPath ?? throw new InvalidOperationException("Can't find the app's own path.");
}
