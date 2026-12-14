using System.Diagnostics;
using Nuvol9.BrowserPicker.Core;

namespace Nuvol9.BrowserPicker;

internal static class BrowserLauncher
{
    /// <summary>
    /// Starts the browser with its extra arguments and the URL as the last argument.
    /// ArgumentList quotes every argument, so a URL can never inject extra switches.
    /// </summary>
    public static void Open(BrowserEntry browser, Uri url)
    {
        if (!File.Exists(browser.ExecutablePath))
        {
            throw new FileNotFoundException($"{browser.Name} was not found at {browser.ExecutablePath}.");
        }

        var psi = new ProcessStartInfo
        {
            FileName = browser.ExecutablePath,
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(browser.ExecutablePath) ?? "",
        };

        foreach (var arg in browser.Arguments)
        {
            psi.ArgumentList.Add(arg);
        }

        psi.ArgumentList.Add(UrlHelper.ToLaunchArgument(url));
        using var _ = Process.Start(psi);
    }

    public static bool CanLaunch(BrowserEntry? browser) =>
        browser is not null && File.Exists(browser.ExecutablePath);
}
