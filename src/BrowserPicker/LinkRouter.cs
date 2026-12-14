using Nuvol9.BrowserPicker.Core;

namespace Nuvol9.BrowserPicker;

/// <summary>Decides where an incoming link goes: matching rule, then fallback browser, then the picker.</summary>
internal static class LinkRouter
{
    public static bool Route(ConfigStore store, string argument, bool forcePicker)
    {
        if (!UrlHelper.TryParseIncoming(argument, out var incoming) || incoming is null)
        {
            Message.Error($"This link can't be opened (only http, https and local web pages are allowed):\n\n{argument}");
            return false;
        }

        var config = store.Load();
        if (config.Browsers.Count == 0)
        {
            config.Browsers = BrowserList.Merge(config.Browsers, BrowserDiscovery.Discover());
            store.Save(config);
        }

        // Rules see the real destination even when Outlook wrapped it in a Safe Link.
        var target = UrlHelper.UnwrapSafeLinks(incoming);
        var toOpen = config.UnwrapSafeLinks ? target : incoming;

        // Holding Shift while clicking a link always shows the picker.
        forcePicker |= (Control.ModifierKeys & Keys.Shift) == Keys.Shift;

        if (!forcePicker)
        {
            var source = SourceProcess.TryGetParentProcessName();
            var rule = RuleEngine.FindMatch(config.Rules, target, source);
            var browser = config.FindBrowser(rule?.BrowserId) ?? (rule is null ? config.FindBrowser(config.FallbackBrowserId) : null);
            if (BrowserLauncher.CanLaunch(browser))
            {
                BrowserLauncher.Open(browser!, toOpen);
                return true;
            }
        }

        using var picker = new PickerForm(config, toOpen, target);
        Application.Run(picker);
        if (picker.Chosen is null)
        {
            return true; // user cancelled
        }

        if (picker.RememberForDomain && !string.IsNullOrEmpty(target.Host))
        {
            // Re-load in case settings changed while the picker was open, then add the rule on top.
            var latest = store.Load();
            latest.Rules.Insert(0, new RoutingRule
            {
                Kind = MatchKind.Domain,
                Pattern = target.Host,
                BrowserId = picker.Chosen.Id,
                Comment = "Added from the picker",
            });
            if (latest.Browsers.Count == 0)
            {
                latest.Browsers = config.Browsers;
            }

            store.Save(latest);
        }

        BrowserLauncher.Open(picker.Chosen, toOpen);
        return true;
    }
}
