using System.Diagnostics;
using System.Drawing;
using Nuvol9.BrowserPicker.Core;

namespace Nuvol9.BrowserPicker;

/// <summary>Settings: Windows registration, fallback behavior, browsers and rules.</summary>
internal sealed class SettingsForm : Form
{
    private const string PickerChoice = "Show the picker";

    private readonly ConfigStore _store;
    private readonly AppConfig _config;

    private readonly Label _status = new() { AutoSize = true, MaximumSize = new Size(560, 0) };
    private readonly ComboBox _fallback = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 320 };
    private readonly CheckBox _unwrap = new() { Text = "Open the real link behind Outlook Safe Links (skips Microsoft's click-time scan)", AutoSize = true };
    private readonly TextBox _testUrl = new() { Width = 420, PlaceholderText = "https://example.com/page" };
    private readonly TextBox _testApp = new() { Width = 120, PlaceholderText = "source app" };
    private readonly Label _testResult = new() { AutoSize = true, MaximumSize = new Size(560, 0) };
    private readonly ListView _browsers = CreateList(("Name", 220), ("Program", 260), ("Arguments", 170), ("Shown", 60));
    private readonly ListView _rules = CreateList(("On", 40), ("Match by", 90), ("Pattern", 230), ("Open in", 200), ("Note", 150));

    public SettingsForm(ConfigStore store)
    {
        _store = store;
        _config = ConfigStore.Clone(store.Load());
        if (_config.Browsers.Count == 0)
        {
            _config.Browsers = BrowserList.Merge(_config.Browsers, BrowserDiscovery.Discover());
        }

        Text = $"{AppInfo.DisplayName} settings";
        Font = new Font("Segoe UI", 9f);
        Size = new Size(820, 560);
        MinimumSize = new Size(700, 460);
        StartPosition = FormStartPosition.CenterScreen;

        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(BuildGeneralTab());
        tabs.TabPages.Add(BuildBrowsersTab());
        tabs.TabPages.Add(BuildRulesTab());

        var save = new Button { Text = "Save", AutoSize = true };
        var close = new Button { Text = "Close", AutoSize = true, DialogResult = DialogResult.Cancel };
        save.Click += (_, _) => Save();
        close.Click += (_, _) => Close();
        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Padding = new Padding(6) };
        bottom.Controls.Add(close);
        bottom.Controls.Add(save);

        Controls.Add(tabs);
        Controls.Add(bottom);
        CancelButton = close;

        RefreshStatus();
        RefreshFallback();
        RefreshBrowsers();
        RefreshRules();
        _unwrap.Checked = _config.UnwrapSafeLinks;
        Activated += (_, _) => RefreshStatus();
    }

    // ---------- General ----------

    private TabPage BuildGeneralTab()
    {
        var page = new TabPage("General") { Padding = new Padding(12) };
        var stack = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };

        stack.Controls.Add(Heading("Windows"));
        stack.Controls.Add(_status);
        var regButtons = Row(
            Btn("Register as browser", () =>
            {
                Registration.Register();
                RefreshStatus();
                Registration.OpenDefaultAppsSettings();
            }),
            Btn("Open Default apps", Registration.OpenDefaultAppsSettings),
            Btn("Unregister", () =>
            {
                if (MessageBox.Show(this, "Remove all of this app's registry entries?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    Registration.Unregister();
                    RefreshStatus();
                }
            }));
        stack.Controls.Add(regButtons);

        stack.Controls.Add(Heading("When no rule matches"));
        stack.Controls.Add(_fallback);
        stack.Controls.Add(new Label
        {
            Text = "Tip: hold Shift while clicking a link to always get the picker.",
            AutoSize = true,
            ForeColor = SystemColors.GrayText,
            Margin = new Padding(3, 4, 3, 3),
        });
        stack.Controls.Add(_unwrap);

        stack.Controls.Add(Heading("Test a link"));
        var test = Btn("Test", TestUrl);
        stack.Controls.Add(Row(_testUrl, _testApp, test));
        stack.Controls.Add(_testResult);

        stack.Controls.Add(Heading("Settings file"));
        var pathLabel = new Label { Text = _store.Path, AutoSize = true, ForeColor = SystemColors.GrayText };
        stack.Controls.Add(pathLabel);
        stack.Controls.Add(Btn("Open folder", () =>
        {
            var dir = Path.GetDirectoryName(_store.Path)!;
            Directory.CreateDirectory(dir);
            Process.Start(new ProcessStartInfo("explorer.exe") { ArgumentList = { dir } });
        }));

        page.Controls.Add(stack);
        return page;
    }

    private void RefreshStatus()
    {
        var registered = Registration.IsRegistered();
        var isDefault = registered && Registration.IsDefaultBrowser();
        _status.Text = !registered
            ? "Not registered. Click \"Register as browser\", then choose this app for HTTP and HTTPS in Windows Settings."
            : isDefault
                ? "Registered and set as your default browser. Links are being routed."
                : "Registered, but not the default browser yet. Click \"Open Default apps\" and choose it for HTTP and HTTPS.";
        _status.ForeColor = isDefault ? Color.DarkGreen : Color.DarkOrange;
    }

    private void RefreshFallback()
    {
        _fallback.Items.Clear();
        _fallback.Items.Add(PickerChoice);
        foreach (var b in _config.Browsers)
        {
            _fallback.Items.Add(b);
        }

        var current = _config.FindBrowser(_config.FallbackBrowserId);
        _fallback.SelectedItem = current is null ? PickerChoice : current;
    }

    private void TestUrl()
    {
        if (!UrlHelper.TryParseIncoming(_testUrl.Text, out var url) || url is null)
        {
            _testResult.Text = "That isn't an http or https link.";
            return;
        }

        var target = UrlHelper.UnwrapSafeLinks(url);
        var rule = RuleEngine.FindMatch(_config.Rules, target, string.IsNullOrWhiteSpace(_testApp.Text) ? null : _testApp.Text);
        var unwrapped = target != url ? $"Safe Link points to {target.Host}. " : "";
        if (rule is not null)
        {
            var browser = _config.FindBrowser(rule.BrowserId);
            _testResult.Text = $"{unwrapped}Rule \"{rule.Kind}: {rule.Pattern}\" matches → {browser?.Name ?? "(missing browser, picker shown)"}";
        }
        else
        {
            var fallback = SelectedFallback();
            _testResult.Text = $"{unwrapped}No rule matches → {fallback?.Name ?? "picker"}";
        }
    }

    private BrowserEntry? SelectedFallback() => _fallback.SelectedItem as BrowserEntry;

    // ---------- Browsers ----------

    private TabPage BuildBrowsersTab()
    {
        var page = new TabPage("Browsers") { Padding = new Padding(8) };
        _browsers.DoubleClick += (_, _) => EditBrowser();

        var buttons = Column(
            Btn("Rescan", () =>
            {
                _config.Browsers = BrowserList.Merge(_config.Browsers, BrowserDiscovery.Discover());
                RefreshBrowsers();
                RefreshFallback();
            }),
            Btn("Add...", () =>
            {
                var entry = new BrowserEntry { IsCustom = true };
                using var form = new BrowserEditForm(entry);
                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    _config.Browsers.Add(entry);
                    RefreshBrowsers();
                    RefreshFallback();
                }
            }),
            Btn("Duplicate as custom", () =>
            {
                if (SelectedBrowser() is not { } source)
                {
                    return;
                }

                var copy = new BrowserEntry
                {
                    IsCustom = true,
                    Name = source.Name + " (custom)",
                    ExecutablePath = source.ExecutablePath,
                    Arguments = [.. source.Arguments],
                };
                using var form = new BrowserEditForm(copy);
                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    _config.Browsers.Add(copy);
                    RefreshBrowsers();
                    RefreshFallback();
                }
            }),
            Btn("Edit...", EditBrowser),
            Btn("Move up", () => MoveBrowser(-1)),
            Btn("Move down", () => MoveBrowser(1)),
            Btn("Remove", () =>
            {
                if (SelectedBrowser() is not { } b)
                {
                    return;
                }

                if (!b.IsCustom)
                {
                    MessageBox.Show(this, "Found browsers come back on the next scan. Use Edit > Hide instead.", Text);
                    return;
                }

                _config.Browsers.Remove(b);
                RefreshBrowsers();
                RefreshFallback();
            }));

        page.Controls.Add(_browsers);
        page.Controls.Add(buttons);
        return page;
    }

    private BrowserEntry? SelectedBrowser() =>
        _browsers.SelectedItems.Count > 0 ? _browsers.SelectedItems[0].Tag as BrowserEntry : null;

    private void EditBrowser()
    {
        if (SelectedBrowser() is not { } b)
        {
            return;
        }

        using var form = new BrowserEditForm(b);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            RefreshBrowsers();
            RefreshFallback();
            RefreshRules();
        }
    }

    private void MoveBrowser(int delta)
    {
        if (SelectedBrowser() is not { } b)
        {
            return;
        }

        var i = _config.Browsers.IndexOf(b);
        var j = i + delta;
        if (j < 0 || j >= _config.Browsers.Count)
        {
            return;
        }

        (_config.Browsers[i], _config.Browsers[j]) = (_config.Browsers[j], _config.Browsers[i]);
        RefreshBrowsers(b);
    }

    private void RefreshBrowsers(BrowserEntry? select = null)
    {
        _browsers.BeginUpdate();
        _browsers.Items.Clear();
        var images = new ImageList { ImageSize = new Size(16, 16), ColorDepth = ColorDepth.Depth32Bit };
        foreach (var b in _config.Browsers)
        {
            var icon = IconCache.For(b.ExecutablePath, 16);
            if (icon is not null)
            {
                images.Images.Add(b.Id, icon);
            }

            var item = new ListViewItem([b.Name, b.ExecutablePath, CommandLine.Join(b.Arguments), b.Hidden ? "no" : "yes"])
            {
                Tag = b,
                ImageKey = b.Id,
                ForeColor = File.Exists(b.ExecutablePath) ? SystemColors.WindowText : Color.Firebrick,
                Selected = ReferenceEquals(b, select),
            };
            _browsers.Items.Add(item);
        }

        _browsers.SmallImageList = images;
        _browsers.EndUpdate();
    }

    // ---------- Rules ----------

    private TabPage BuildRulesTab()
    {
        var page = new TabPage("Rules") { Padding = new Padding(8) };
        _rules.CheckBoxes = true;
        _rules.ItemChecked += (_, e) =>
        {
            if (e.Item.Tag is RoutingRule r)
            {
                r.Enabled = e.Item.Checked;
            }
        };
        _rules.DoubleClick += (_, _) => EditRule();

        var buttons = Column(
            Btn("Add...", () =>
            {
                if (_config.Browsers.Count == 0)
                {
                    MessageBox.Show(this, "Add or scan for a browser first.", Text);
                    return;
                }

                var rule = new RoutingRule();
                using var form = new RuleEditForm(rule, _config.Browsers);
                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    _config.Rules.Add(rule);
                    RefreshRules(rule);
                }
            }),
            Btn("Edit...", EditRule),
            Btn("Move up", () => MoveRule(-1)),
            Btn("Move down", () => MoveRule(1)),
            Btn("Remove", () =>
            {
                if (SelectedRule() is { } r)
                {
                    _config.Rules.Remove(r);
                    RefreshRules();
                }
            }));

        var help = new Label
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(0, 0, 0, 6),
            Text = "Rules are checked from top to bottom. The first one that matches decides the browser.",
        };

        page.Controls.Add(_rules);
        page.Controls.Add(help);
        page.Controls.Add(buttons);
        return page;
    }

    private RoutingRule? SelectedRule() =>
        _rules.SelectedItems.Count > 0 ? _rules.SelectedItems[0].Tag as RoutingRule : null;

    private void EditRule()
    {
        if (SelectedRule() is not { } r)
        {
            return;
        }

        using var form = new RuleEditForm(r, _config.Browsers);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            RefreshRules(r);
        }
    }

    private void MoveRule(int delta)
    {
        if (SelectedRule() is not { } r)
        {
            return;
        }

        var i = _config.Rules.IndexOf(r);
        var j = i + delta;
        if (j < 0 || j >= _config.Rules.Count)
        {
            return;
        }

        (_config.Rules[i], _config.Rules[j]) = (_config.Rules[j], _config.Rules[i]);
        RefreshRules(r);
    }

    private void RefreshRules(RoutingRule? select = null)
    {
        _rules.BeginUpdate();
        _rules.Items.Clear();
        foreach (var r in _config.Rules)
        {
            var browser = _config.FindBrowser(r.BrowserId);
            var item = new ListViewItem(["", r.Kind.ToString(), r.Pattern, browser?.Name ?? "(missing)", r.Comment ?? ""])
            {
                Tag = r,
                Checked = r.Enabled,
                Selected = ReferenceEquals(r, select),
                ForeColor = browser is null ? Color.Firebrick : SystemColors.WindowText,
            };
            _rules.Items.Add(item);
        }

        _rules.EndUpdate();
    }

    // ---------- Save ----------

    private void Save()
    {
        _config.FallbackBrowserId = SelectedFallback()?.Id;
        _config.UnwrapSafeLinks = _unwrap.Checked;
        _store.Save(_config);
        Text = $"{AppInfo.DisplayName} settings (saved)";
    }

    // ---------- Small UI helpers ----------

    private static ListView CreateList(params (string Title, int Width)[] columns)
    {
        var list = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            MultiSelect = false,
            HideSelection = false,
        };
        foreach (var (title, width) in columns)
        {
            list.Columns.Add(title, width);
        }

        return list;
    }

    private static Label Heading(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Font = new Font("Segoe UI Semibold", 10f),
        Margin = new Padding(3, 12, 3, 4),
    };

    private static Button Btn(string text, Action onClick)
    {
        var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(110, 0) };
        b.Click += (_, _) => onClick();
        return b;
    }

    private static FlowLayoutPanel Row(params Control[] controls)
    {
        var row = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
        row.Controls.AddRange(controls);
        return row;
    }

    private static FlowLayoutPanel Column(params Control[] controls)
    {
        var col = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(6, 0, 0, 0),
        };
        foreach (var c in controls)
        {
            c.Width = 150;
            col.Controls.Add(c);
        }

        return col;
    }
}
