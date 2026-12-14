using System.Drawing;
using Nuvol9.BrowserPicker.Core;

namespace Nuvol9.BrowserPicker;

/// <summary>
/// Small window shown near the mouse: one button per browser. Keys 1-9 pick, Enter picks the
/// first, Esc cancels. "Always open ... here" saves a domain rule.
/// </summary>
internal sealed class PickerForm : Form
{
    private readonly CheckBox _remember;

    public BrowserEntry? Chosen { get; private set; }

    public bool RememberForDomain => _remember.Checked;

    public PickerForm(AppConfig config, Uri url, Uri ruleTarget)
    {
        var browsers = config.Browsers
            .Where(b => !b.Hidden && BrowserLauncher.CanLaunch(b))
            .ToList();

        Text = AppInfo.DisplayName;
        FormBorderStyle = FormBorderStyle.FixedToolWindow;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        ShowInTaskbar = true;
        KeyPreview = true;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(10);
        Font = new Font("Segoe UI", 9.5f);

        var layout = new TableLayoutPanel
        {
            ColumnCount = 1,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
        };

        var urlText = UrlHelper.ToLaunchArgument(url);
        var urlLabel = new Label
        {
            Text = urlText.Length > 70 ? urlText[..67] + "..." : urlText,
            AutoSize = true,
            MaximumSize = new Size(420, 0),
            ForeColor = SystemColors.GrayText,
            Margin = new Padding(3, 0, 3, 8),
        };
        new ToolTip().SetToolTip(urlLabel, urlText);
        layout.Controls.Add(urlLabel);

        if (browsers.Count == 0)
        {
            layout.Controls.Add(new Label
            {
                Text = "No browsers found. Open settings to scan or add one.",
                AutoSize = true,
            });
        }

        for (var i = 0; i < browsers.Count; i++)
        {
            var browser = browsers[i];
            var button = new Button
            {
                Text = (i < 9 ? $"&{i + 1}   " : "     ") + browser.Name,
                Image = IconCache.For(browser.ExecutablePath, 24),
                ImageAlign = ContentAlignment.MiddleLeft,
                TextAlign = ContentAlignment.MiddleLeft,
                TextImageRelation = TextImageRelation.ImageBeforeText,
                Width = 400,
                Height = 40,
                Padding = new Padding(6, 0, 0, 0),
                Margin = new Padding(3, 2, 3, 2),
                Tag = browser,
            };
            button.Click += (_, _) => Choose(browser);
            layout.Controls.Add(button);
        }

        var host = ruleTarget.IsFile ? "" : ruleTarget.Host;
        _remember = new CheckBox
        {
            Text = host.Length > 0 ? $"Always open {host} in the browser I pick" : "Remember",
            AutoSize = true,
            Enabled = host.Length > 0,
            Margin = new Padding(3, 8, 3, 3),
        };
        layout.Controls.Add(_remember);

        var bottom = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 4, 0, 0),
        };
        var cancel = new Button { Text = "Cancel", AutoSize = true, DialogResult = DialogResult.Cancel };
        cancel.Click += (_, _) => Close();
        var copy = new Button { Text = "Copy link", AutoSize = true };
        copy.Click += (_, _) =>
        {
            Clipboard.SetText(urlText);
            Close();
        };
        bottom.Controls.Add(cancel);
        bottom.Controls.Add(copy);
        layout.Controls.Add(bottom);

        Controls.Add(layout);
        CancelButton = cancel;

        KeyDown += (_, e) =>
        {
            if (e.KeyCode is >= Keys.D1 and <= Keys.D9 || e.KeyCode is >= Keys.NumPad1 and <= Keys.NumPad9)
            {
                var index = e.KeyCode >= Keys.NumPad1 ? e.KeyCode - Keys.NumPad1 : e.KeyCode - Keys.D1;
                if (index < browsers.Count)
                {
                    e.Handled = true;
                    Choose(browsers[index]);
                }
            }
            else if (e.KeyCode == Keys.Enter && browsers.Count > 0 && ActiveControl is not Button)
            {
                e.Handled = true;
                Choose(browsers[0]);
            }
        };

        Load += (_, _) => PlaceNearCursor();
        Shown += (_, _) => Activate();
    }

    private void Choose(BrowserEntry browser)
    {
        Chosen = browser;
        Close();
    }

    private void PlaceNearCursor()
    {
        var cursor = Cursor.Position;
        var area = Screen.FromPoint(cursor).WorkingArea;
        var x = Math.Clamp(cursor.X - Width / 2, area.Left, Math.Max(area.Left, area.Right - Width));
        var y = Math.Clamp(cursor.Y - 40, area.Top, Math.Max(area.Top, area.Bottom - Height));
        Location = new Point(x, y);
    }
}
