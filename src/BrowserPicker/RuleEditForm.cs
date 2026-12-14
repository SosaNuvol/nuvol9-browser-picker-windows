using System.Drawing;
using Nuvol9.BrowserPicker.Core;

namespace Nuvol9.BrowserPicker;

internal sealed class RuleEditForm : Form
{
    private readonly ComboBox _kind = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 300 };
    private readonly TextBox _pattern = new() { Width = 300 };
    private readonly ComboBox _browser = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 300 };
    private readonly TextBox _comment = new() { Width = 300 };
    private readonly CheckBox _enabled = new() { Text = "Enabled", AutoSize = true };
    private readonly Label _hint = new() { AutoSize = true, MaximumSize = new Size(300, 0), ForeColor = SystemColors.GrayText };

    public RoutingRule Rule { get; }

    public RuleEditForm(RoutingRule rule, IReadOnlyList<BrowserEntry> browsers)
    {
        Rule = rule;
        Text = "Rule";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(10);

        foreach (var kind in Enum.GetValues<MatchKind>())
        {
            _kind.Items.Add(kind);
        }

        _browser.Items.AddRange([.. browsers]);
        _kind.SelectedItem = rule.Kind;
        _pattern.Text = rule.Pattern;
        _browser.SelectedItem = browsers.FirstOrDefault(b => string.Equals(b.Id, rule.BrowserId, StringComparison.OrdinalIgnoreCase));
        if (_browser.SelectedIndex < 0 && _browser.Items.Count > 0)
        {
            _browser.SelectedIndex = 0;
        }

        _comment.Text = rule.Comment ?? "";
        _enabled.Checked = rule.Enabled;
        _kind.SelectedIndexChanged += (_, _) => UpdateHint();
        UpdateHint();

        var grid = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Fill };
        void Row(string label, Control control)
        {
            grid.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 7, 8, 3) });
            grid.Controls.Add(control);
        }

        Row("Match by", _kind);
        Row("Pattern", _pattern);
        grid.Controls.Add(new Label());
        grid.Controls.Add(_hint);
        Row("Open in", _browser);
        Row("Note", _comment);
        grid.Controls.Add(new Label());
        grid.Controls.Add(_enabled);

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

    private void UpdateHint()
    {
        _hint.Text = (_kind.SelectedItem as MatchKind?) switch
        {
            MatchKind.Domain => "e.g. github.com (also matches subdomains). Separate several with commas.",
            MatchKind.UrlContains => "Text anywhere in the link, e.g. /teams/",
            MatchKind.UrlPrefix => "Start of the link, e.g. https://portal.azure.com/",
            MatchKind.Regex => @"A .NET regular expression, e.g. ^https://(dev|qa)\.contoso\.com/",
            MatchKind.SourceApp => "App that opened the link, e.g. outlook, ms-teams, slack. Best effort.",
            _ => "",
        };
    }

    private void Accept()
    {
        if (_kind.SelectedItem is not MatchKind kind)
        {
            return;
        }

        var error = RuleEngine.Validate(kind, _pattern.Text);
        if (error is not null)
        {
            MessageBox.Show(this, error, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_browser.SelectedItem is not BrowserEntry browser)
        {
            MessageBox.Show(this, "Pick a browser.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Rule.Kind = kind;
        Rule.Pattern = _pattern.Text.Trim();
        Rule.BrowserId = browser.Id;
        Rule.Comment = string.IsNullOrWhiteSpace(_comment.Text) ? null : _comment.Text.Trim();
        Rule.Enabled = _enabled.Checked;
        DialogResult = DialogResult.OK;
        Close();
    }
}
