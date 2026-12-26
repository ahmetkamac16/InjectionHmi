using System.ComponentModel;
using InjectionHmi.Core.Common;
using InjectionHmi.Core.Synchronization;
using InjectionHmi.Core.Users;
using InjectionHmi.WinForms.Controls;
using InjectionHmi.WinForms.Localization;
using InjectionHmi.WinForms.Presenters;
using InjectionHmi.WinForms.Theme;

namespace InjectionHmi.WinForms.Screens;

/// <summary>
/// İlk kurulum: veritabanında hiç kullanıcı yokken ilk yönetici hesabı burada oluşturulur.
/// Repoda varsayılan kullanıcı ya da parola yoktur.
/// </summary>
internal sealed class InitialSetupScreen : UserControl, IHmiScreen
{
    private const int CardWidth = 560;
    private const int CardHeight = 560;
    private const int LabelHeight = 24;
    private const int DescriptionHeight = 72;

    private readonly LoginPresenter _presenter;
    private readonly TextBox _userNameBox = new();
    private readonly TextBox _displayNameBox = new();
    private readonly TextBox _passwordBox = new();
    private readonly TextBox _passwordAgainBox = new();
    private readonly Label _messageLabel = new();
    private readonly HmiButton _createButton = new() { Text = UiText.CreateAdministratorButton, Dock = DockStyle.Bottom };
    private bool _isBusy;

    public InitialSetupScreen(LoginPresenter presenter)
    {
        ArgumentNullException.ThrowIfNull(presenter);
        _presenter = presenter;

        BackColor = HmiTheme.Background;
        Controls.Add(CreateCenteredCard());

        _createButton.Click += async (_, _) => await CreateAdministratorAsync();
    }

    /// <summary>İlk yönetici oluşturulunca tetiklenir; ardından giriş ekranı açılır.</summary>
    public event EventHandler? SetupCompleted;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Control View => this;

    public void ShowSnapshot(HmiSnapshot snapshot) => ArgumentNullException.ThrowIfNull(snapshot);

    private Control CreateCenteredCard()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 3, BackColor = HmiTheme.Background };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, CardWidth));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, CardHeight));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        var card = new CardPanel { Dock = DockStyle.Fill, Title = UiText.SetupTitle };

        _messageLabel.Dock = DockStyle.Bottom;
        _messageLabel.Height = 2 * LabelHeight;
        _messageLabel.Font = HmiTheme.CaptionBoldFont;
        _messageLabel.ForeColor = HmiTheme.Abnormal;

        // Dock sırası: sonra eklenen dışta yerleşir; alanlar yukarıdan aşağı ters sırayla eklenir.
        card.Controls.Add(_messageLabel);
        card.Controls.Add(_createButton);
        AddField(card, UiText.FieldPasswordAgain, _passwordAgainBox, isSecret: true);
        AddField(card, UiText.FieldPassword, _passwordBox, isSecret: true);
        AddField(card, UiText.FieldDisplayName, _displayNameBox, isSecret: false);
        AddField(card, UiText.FieldUserName, _userNameBox, isSecret: false);
        card.Controls.Add(new Label
        {
            Text = UiText.SetupDescription,
            Dock = DockStyle.Top,
            Height = DescriptionHeight,
            ForeColor = HmiTheme.TextSecondary,
            Font = HmiTheme.CaptionFont,
        });

        root.Controls.Add(card, 1, 1);
        return root;
    }

    private static void AddField(Control parent, string label, TextBox box, bool isSecret)
    {
        box.Dock = DockStyle.Top;
        box.Font = HmiTheme.StationTextFont;
        box.UseSystemPasswordChar = isSecret;
        box.MaxLength = isSecret ? CredentialRules.MaxPasswordLength : CredentialRules.MaxDisplayNameLength;

        parent.Controls.Add(box);
        parent.Controls.Add(new Label
        {
            Text = label,
            Dock = DockStyle.Top,
            Height = LabelHeight,
            Font = HmiTheme.CaptionBoldFont,
            ForeColor = HmiTheme.TextSecondary,
            TextAlign = ContentAlignment.BottomLeft,
        });
    }

    private async Task CreateAdministratorAsync()
    {
        if (_isBusy)
        {
            return;
        }

        if (_passwordBox.Text != _passwordAgainBox.Text)
        {
            _messageLabel.Text = UiText.SecretsDoNotMatch;
            return;
        }

        _isBusy = true;
        _createButton.Enabled = false;

        try
        {
            Result result = await _presenter.CreateInitialAdministratorAsync(
                _userNameBox.Text.Trim(),
                _displayNameBox.Text,
                _passwordBox.Text,
                CancellationToken.None);

            if (result.IsSuccess)
            {
                _passwordBox.Clear();
                _passwordAgainBox.Clear();
                _messageLabel.Text = string.Empty;
                SetupCompleted?.Invoke(this, EventArgs.Empty);
                return;
            }

            _messageLabel.Text = UiText.DescribeUserError(result.Error);
        }
        catch (Exception)
        {
            _messageLabel.Text = UiText.SaveFailed;
        }
        finally
        {
            _isBusy = false;
            _createButton.Enabled = true;
        }
    }
}
