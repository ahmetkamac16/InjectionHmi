using System.ComponentModel;
using InjectionHmi.Core.Users;
using InjectionHmi.WinForms.Localization;

namespace InjectionHmi.WinForms.Controls;

/// <summary>
/// Dokunmatik ekran için sayısal tuş takımı (PIN girişi). Girilen değer yalnızca bellekte tutulur
/// ve ekranda maskelenmiş gösterilir.
/// </summary>
internal sealed class NumericKeypad : TableLayoutPanel
{
    private const int KeyColumns = 3;
    private const int KeyRows = 4;

    private string _value = string.Empty;

    public NumericKeypad()
    {
        ColumnCount = KeyColumns;
        RowCount = KeyRows;

        for (int column = 0; column < KeyColumns; column++)
        {
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / KeyColumns));
        }

        for (int row = 0; row < KeyRows; row++)
        {
            RowStyles.Add(new RowStyle(SizeType.Percent, 100F / KeyRows));
        }

        foreach (string digit in new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9" })
        {
            AddKey(digit, () => Append(digit));
        }

        AddKey(UiText.KeypadClear, Clear);
        AddKey("0", () => Append("0"));
        AddKey(UiText.KeypadBackspace, RemoveLast);
    }

    public event EventHandler? ValueChanged;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Value => _value;

    public void Clear()
    {
        _value = string.Empty;
        ValueChanged?.Invoke(this, EventArgs.Empty);
    }

    private void AddKey(string text, Action onClick)
    {
        var button = new HmiButton { Text = text };
        button.Click += (_, _) => onClick();
        Controls.Add(button);
    }

    private void Append(string digit)
    {
        if (_value.Length >= CredentialRules.MaxPinLength)
        {
            return;
        }

        _value += digit;
        ValueChanged?.Invoke(this, EventArgs.Empty);
    }

    private void RemoveLast()
    {
        if (_value.Length == 0)
        {
            return;
        }

        _value = _value[..^1];
        ValueChanged?.Invoke(this, EventArgs.Empty);
    }
}
