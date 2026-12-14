using Nuvol9.BrowserPicker.Core;

namespace Nuvol9.BrowserPicker;

internal sealed class BrowserEditForm : Form
{
    private readonly TextBox _name = new() { Width = 360 };
    private readonly TextBox _path = new() { Width = 360 };
    private readonly TextBox _args = new() { Width = 360 };
    private readonly CheckBox _hidden = new() { Text = "Hide from the picker (rules can still use it)", AutoSize = true };

    public BrowserEntry Browser { get; }

    public BrowserEditForm(BrowserEntry browser)
    {
        Browser = browser;
        Text = browser.IsCustom ? "Browser" : "Browser (found automatically)";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(10);

        _name.Text = browser.Name;
        _path.Text = browser.ExecutablePath;
        _args.Text = CommandLine.Join(browser.Arguments);
        _hidden.Checked = browser.Hidden;

        // Discovered browsers are rebuilt on every scan, so only the name and visibility stick.
        _path.ReadOnly = _args.ReadOnly = !browser.IsCustom;

        var browse = new Button { Text = "Browse...", AutoSize = true, Enabled = browser.IsCustom };
        browse.Click += (_, _) =>
        {
            using var dialog = new OpenFileDialog { Filter = "Programs (*.exe)|*.exe", FileName = _path.Text };
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                _path.Text = dialog.FileName;
            }
        };

        var grid = new TableLayoutPanel { ColumnCount = 3, AutoSize = true, Dock = DockStyle.Fill };
        void Row(string label, Control control, Control? extra = null)
        {
            grid.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 7, 8, 3) });
            grid.Controls.Add(control);
            grid.Controls.Add(extra ?? new Label());
        }

        Row("Name", _name);
        Row("Program", _path, browse);
        Row("Arguments", _args);
        grid.Controls.Add(new Label());
        grid.Controls.Add(new Label
        {
            Text = "Added before the link, e.g. --incognito or --profile-directory=\"Profile 2\"",
            AutoSize = true,
            ForeColor = System.Drawing.SystemColors.GrayText,
        });
        grid.Controls.Add(new Label());
        grid.Controls.Add(new Label());
        grid.Controls.Add(_hidden);
        grid.Controls.Add(new Label());

        var ok = new Button { Text = "OK", AutoSize = true };
        var cancel = new Button { Text = "Cancel", AutoSize = true, DialogResult = DialogResult.Cancel };
        ok.Click += (_, _) => Accept();
        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(ok);
        grid.Controls.Add(new Label());
        grid.Controls.Add(buttons);

        Controls.Add(grid);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    private void Accept()
    {
        if (string.IsNullOrWhiteSpace(_name.Text))
        {
            MessageBox.Show(this, "Give the browser a name.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (Browser.IsCustom && !File.Exists(_path.Text))
        {
            MessageBox.Show(this, "That program doesn't exist.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Browser.Name = _name.Text.Trim();
        Browser.Hidden = _hidden.Checked;
        if (Browser.IsCustom)
        {
            Browser.ExecutablePath = _path.Text.Trim();
            Browser.Arguments = CommandLine.Split(_args.Text);
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}
