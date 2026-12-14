using Nuvol9.BrowserPicker.Core;

namespace Nuvol9.BrowserPicker;

internal static class Program
{
    /// <summary>
    /// Usage:
    ///   Nuvol9BrowserPicker.exe                 open settings
    ///   Nuvol9BrowserPicker.exe &lt;url&gt;           route a link (this is what Windows calls)
    ///   Nuvol9BrowserPicker.exe --pick &lt;url&gt;    always show the picker for this link
    ///   Nuvol9BrowserPicker.exe --register      register as a browser for this user
    ///   Nuvol9BrowserPicker.exe --unregister    remove every registry entry the app made
    ///   add --quiet to --register / --unregister to skip the confirmation message
    /// </summary>
    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        var quiet = args.Any(a => a.Equals("--quiet", StringComparison.OrdinalIgnoreCase));
        var forcePicker = args.Any(a => a.Equals("--pick", StringComparison.OrdinalIgnoreCase));
        var positional = args.Where(a => !a.StartsWith("--", StringComparison.Ordinal)).ToList();
        var command = args.FirstOrDefault(a => a.StartsWith("--", StringComparison.Ordinal) && a != "--quiet" && a != "--pick")
            ?.ToLowerInvariant();

        try
        {
            switch (command)
            {
                case "--register":
                    Registration.Register();
                    if (!quiet)
                    {
                        Message.Info($"{AppInfo.DisplayName} is registered as a browser.\n\n" +
                                     "Windows Settings will open next. Choose it for HTTP and HTTPS to start routing links.");
                        Registration.OpenDefaultAppsSettings();
                    }

                    return 0;

                case "--unregister":
                    Registration.Unregister();
                    if (!quiet)
                    {
                        Message.Info($"{AppInfo.DisplayName} was removed from the registry.\n\n" +
                                     "Pick another default browser in Settings > Apps > Default apps.");
                    }

                    return 0;

                case "--settings":
                case null when positional.Count == 0:
                    Application.Run(new SettingsForm(ConfigStore.CreateDefault()));
                    return 0;

                case null:
                case "--pick":
                    if (positional.Count == 0)
                    {
                        Message.Error("No link was given.");
                        return 2;
                    }

                    return LinkRouter.Route(ConfigStore.CreateDefault(), positional[0], forcePicker) ? 0 : 1;

                default:
                    Message.Error($"Unknown option {command}.");
                    return 2;
            }
        }
        catch (Exception ex)
        {
            Message.Error(ex.Message);
            return 1;
        }
    }
}

internal static class Message
{
    public static void Info(string text) =>
        MessageBox.Show(text, AppInfo.DisplayName, MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static void Error(string text) =>
        MessageBox.Show(text, AppInfo.DisplayName, MessageBoxButtons.OK, MessageBoxIcon.Error);
}
