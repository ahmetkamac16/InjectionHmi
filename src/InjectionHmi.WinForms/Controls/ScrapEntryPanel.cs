using InjectionHmi.Core.Production;
using InjectionHmi.WinForms.Localization;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Controls;

/// <summary>
/// Manuel hurda girişi: neden seçimi, adet (− / +) ve kaydet düğmesi.
/// Makinenin algılayamadığı hatalı parçalar için kullanılır.
/// </summary>
internal sealed class ScrapEntryPanel : UserControl
{
    private const int ReasonColumns = 3;
    private const int TitleHeight = 34;
    private const int QuantityRowHeight = 64;
    private const int MessageHeight = 26;
    private const int StepButtonWidth = 72;
    private const int QuantityLabelWidth = 90;

    private static readonly ScrapReason[] _reasons =
    [
        ScrapReason.ShortShot,
        ScrapReason.Flash,
        ScrapReason.SinkMark,
        ScrapReason.Splay,
        ScrapReason.Other,
    ];

    private readonly Label _titleLabel = new();
    private readonly Label _messageLabel = new();
    private readonly Label _quantityLabel = new();
    private readonly StationButton _decreaseButton = new() { Text = "−", Dock = DockStyle.Left, Width = StepButtonWidth };
    private readonly StationButton _increaseButton = new() { Text = "+", Dock = DockStyle.Left, Width = StepButtonWidth };
    private readonly StationButton _saveButton = new() { Text = UiText.SaveScrap, Dock = DockStyle.Fill };
    private readonly Dictionary<ScrapReason, StationButton> _reasonButtons = [];

    private ScrapReason? _selectedReason;
    private int _quantity = 1;
    private bool _isBusy;

    public ScrapEntryPanel()
    {
        BackColor = HmiTheme.Surface;
        Padding = new Padding(10);
        BorderStyle = BorderStyle.FixedSingle;

        _titleLabel.Text = UiText.ManualScrapTitle;
        _titleLabel.Font = HmiTheme.StationTitleFont;
        _titleLabel.ForeColor = HmiTheme.TextPrimary;
        _titleLabel.Dock = DockStyle.Top;
        _titleLabel.Height = TitleHeight;
        _titleLabel.TextAlign = ContentAlignment.MiddleLeft;

        _messageLabel.Font = HmiTheme.CaptionBoldFont;
        _messageLabel.Dock = DockStyle.Bottom;
        _messageLabel.Height = MessageHeight;
        _messageLabel.TextAlign = ContentAlignment.MiddleLeft;
        _messageLabel.AutoEllipsis = true;

        // Dock sırası: sonra eklenen dışta yerleşir. Yukarıdan aşağı başlık, nedenler, adet satırı, mesaj.
        Controls.Add(CreateReasonGrid());
        Controls.Add(CreateQuantityRow());
        Controls.Add(_messageLabel);
        Controls.Add(_titleLabel);

        _decreaseButton.Click += (_, _) => ChangeQuantity(-1);
        _increaseButton.Click += (_, _) => ChangeQuantity(+1);
        _saveButton.Click += (_, _) => OnSaveClicked();

        UpdateControls();
    }

    public event EventHandler<ScrapRequestedEventArgs>? ScrapRequested;

    public void SetBusy(bool isBusy)
    {
        _isBusy = isBusy;
        UpdateControls();
    }

    public void ShowMessage(string message, bool isError)
    {
        _messageLabel.Text = message;
        _messageLabel.ForeColor = isError ? HmiTheme.Abnormal : HmiTheme.TextSecondary;
    }

    /// <summary>Başarılı kayıttan sonra form sıfırlanır; aynı giriş yanlışlıkla iki kez yapılmasın.</summary>
    public void Reset()
    {
        _selectedReason = null;
        _quantity = 1;
        UpdateControls();
    }

    private TableLayoutPanel CreateReasonGrid()
    {
        int rowCount = (_reasons.Length + ReasonColumns - 1) / ReasonColumns;
        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = ReasonColumns, RowCount = rowCount };

        for (int column = 0; column < ReasonColumns; column++)
        {
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / ReasonColumns));
        }

        for (int row = 0; row < rowCount; row++)
        {
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F / rowCount));
        }

        foreach (ScrapReason reason in _reasons)
        {
            var button = new StationButton { Text = UiText.DescribeScrapReason(reason) };
            button.Click += (_, _) =>
            {
                _selectedReason = reason;
                UpdateControls();
            };

            _reasonButtons[reason] = button;
            grid.Controls.Add(button);
        }

        return grid;
    }

    private Panel CreateQuantityRow()
    {
        var row = new Panel { Dock = DockStyle.Bottom, Height = QuantityRowHeight, Padding = new Padding(0, 4, 0, 0) };

        _quantityLabel.Dock = DockStyle.Left;
        _quantityLabel.Width = QuantityLabelWidth;
        _quantityLabel.Font = HmiTheme.StationValueFont;
        _quantityLabel.ForeColor = HmiTheme.TextPrimary;
        _quantityLabel.TextAlign = ContentAlignment.MiddleCenter;

        // Dock sırası: Fill olan kaydet düğmesi önce, soldakiler sağdan sola eklenir.
        row.Controls.Add(_saveButton);
        row.Controls.Add(_increaseButton);
        row.Controls.Add(_quantityLabel);
        row.Controls.Add(_decreaseButton);
        return row;
    }

    private void ChangeQuantity(int delta)
    {
        _quantity = Math.Clamp(_quantity + delta, 1, ManualScrapEntry.MaxQuantity);
        UpdateControls();
    }

    private void OnSaveClicked()
    {
        if (_selectedReason is not { } reason || _isBusy)
        {
            ShowMessage(UiText.SelectScrapReason, isError: true);
            return;
        }

        ScrapRequested?.Invoke(this, new ScrapRequestedEventArgs(reason, _quantity));
    }

    private void UpdateControls()
    {
        _quantityLabel.Text = ValueFormatter.FormatCount(_quantity);

        foreach ((ScrapReason reason, StationButton button) in _reasonButtons)
        {
            button.IsSelected = reason == _selectedReason;
            button.Enabled = !_isBusy;
        }

        _decreaseButton.Enabled = !_isBusy && _quantity > 1;
        _increaseButton.Enabled = !_isBusy && _quantity < ManualScrapEntry.MaxQuantity;
        _saveButton.Enabled = !_isBusy && _selectedReason is not null;
    }
}

internal sealed class ScrapRequestedEventArgs(ScrapReason reason, int quantity) : EventArgs
{
    public ScrapReason Reason { get; } = reason;

    public int Quantity { get; } = quantity;
}
