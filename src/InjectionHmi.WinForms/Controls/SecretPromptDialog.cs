using InjectionHmi.WinForms.Localization;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Controls;

/// <summary>
/// Maskeli alanlarla PIN / parola soran küçük pencere (sıfırlama ve demo kullanıcıları için).
/// Değerler yalnızca bellekte tutulur.
/// </summary>
internal sealed class SecretPromptDialog : Form
{
    private const int DialogWidth = 460;
    private const int FieldHeight = 30;
    private const int LabelHeight = 22;
    private const int ButtonWidth = 130;

    private readonly TextBox[] _fields;

    public SecretPromptDialog(string title, string? description, IReadOnlyList<string> fieldLabels)
    {
        ArgumentNullException.ThrowIfNull(fieldLabels);

        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        BackColor = HmiTheme.Surface;
        Font = HmiTheme.CaptionFont;
        KeyPreview = true;

        var layout = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(HmiTheme.SpacingLarge),
            AutoSize = true,
        };

        int contentWidth = DialogWidth - (2 * HmiTheme.SpacingLarge);

        if (description is not null)
        {
            layout.Controls.Add(new Label
            {
                Text = description,
                Width = contentWidth,
                AutoSize = false,
                Height = 3 * LabelHeight,
                ForeColor = HmiTheme.TextSecondary,
            });
        }

        _fields = fieldLabels
            .Select(label =>
            {
                layout.Controls.Add(new Label { Text = label, Width = contentWidth, Height = LabelHeight, TextAlign = ContentAlignment.BottomLeft });
                var box = new TextBox { Width = contentWidth, Height = FieldHeight, UseSystemPasswordChar = true, Font = HmiTheme.StationTextFont };
                layout.Controls.Add(box);
                return box;
            })
            .ToArray();

        var buttons = new FlowLayoutPanel { Width = contentWidth, Height = HmiButton.CompactHeight + HmiTheme.Spacing, FlowDirection = FlowDirection.RightToLeft, Margin = new Padding(0, HmiTheme.Spacing, 0, 0) };
        HmiButton okButton = HmiButton.CreateCompact(UiText.OkButton, ButtonWidth);
        HmiButton cancelButton = HmiButton.CreateCompact(UiText.CancelButton, ButtonWidth);
        okButton.Click += (_, _) => CloseWith(DialogResult.OK);
        cancelButton.Click += (_, _) => CloseWith(DialogResult.Cancel);
        buttons.Controls.Add(okButton);
        buttons.Controls.Add(cancelButton);
        layout.Controls.Add(buttons);

        Controls.Add(layout);
        ClientSize = new Size(DialogWidth, layout.PreferredSize.Height);

        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                CloseWith(DialogResult.OK);
            }
            else if (e.KeyCode == Keys.Escape)
            {
                CloseWith(DialogResult.Cancel);
            }
        };
    }

    /// <summary>Alanlara girilen değerler (etiket sırasıyla).</summary>
    public IReadOnlyList<string> Values => _fields.Select(box => box.Text).ToArray();

    private void CloseWith(DialogResult result)
    {
        DialogResult = result;
        Close();
    }
}
