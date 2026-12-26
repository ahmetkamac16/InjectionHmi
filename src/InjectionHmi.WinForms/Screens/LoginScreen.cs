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
/// Giriş ekranı: solda kullanıcı listesi, sağda seçilen kullanıcıya göre PIN tuş takımı
/// (operatör) ya da parola alanı (diğer roller).
/// </summary>
internal sealed class LoginScreen : UserControl, IHmiScreen
{
    private const int CardWidth = 940;
    private const int CardHeight = 620;
    private const int UserButtonHeight = 64;
    private const int LabelHeight = 32;
    private const int PinDisplayHeight = 52;

    private readonly LoginPresenter _presenter;
    private readonly FlowLayoutPanel _userList = new();
    private readonly Label _selectedUserLabel = new();
    private readonly Label _hintLabel = new();
    private readonly Label _pinDisplay = new();
    private readonly Label _messageLabel = new();
    private readonly NumericKeypad _keypad = new() { Dock = DockStyle.Fill };
    private readonly TextBox _passwordBox = new();
    private readonly Panel _pinPanel = new() { Dock = DockStyle.Fill };
    private readonly Panel _passwordPanel = new() { Dock = DockStyle.Fill };
    private readonly HmiButton _signInButton = new() { Text = UiText.SignInButton, Dock = DockStyle.Bottom };
    private readonly List<HmiButton> _userButtons = [];

    private HmiSnapshot _snapshot = HmiSnapshot.Empty;
    private UserSummary? _selectedUser;
    private bool _isBusy;

    public LoginScreen(LoginPresenter presenter)
    {
        ArgumentNullException.ThrowIfNull(presenter);
        _presenter = presenter;

        BackColor = HmiTheme.Background;
        Controls.Add(CreateCenteredCard());

        _keypad.ValueChanged += (_, _) => UpdatePinDisplay();
        _signInButton.Click += async (_, _) => await SignInAsync();
        _passwordBox.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await SignInAsync();
            }
        };
    }

    /// <summary>Başarılı girişten sonra tetiklenir; oturum <c>UserSessionContext</c> içindedir.</summary>
    public event EventHandler? SignedIn;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Control View => this;

    public void ShowSnapshot(HmiSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _snapshot = snapshot;
    }

    /// <summary>Ekran her açıldığında kullanıcı listesi yenilenir ve seçim sıfırlanır.</summary>
    public async Task PrepareAsync()
    {
        SelectUser(null);
        ShowMessage(string.Empty, isError: false);

        try
        {
            IReadOnlyList<UserSummary> users = await _presenter.GetSignInUsersAsync(CancellationToken.None);
            ShowUsers(users);
        }
        catch (Exception)
        {
            ShowMessage(UiText.SaveFailed, isError: true);
        }
    }

    private Control CreateCenteredCard()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 3, BackColor = HmiTheme.Background };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, CardWidth));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, CardHeight));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        var card = new CardPanel { Dock = DockStyle.Fill, Title = UiText.LoginTitle };
        var columns = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44F));
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56F));
        columns.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        columns.Controls.Add(CreateUserColumn(), 0, 0);
        columns.Controls.Add(CreateCredentialColumn(), 1, 0);

        card.Controls.Add(columns);
        root.Controls.Add(card, 1, 1);
        return root;
    }

    private Control CreateUserColumn()
    {
        var column = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, HmiTheme.Spacing, 0) };

        _userList.Dock = DockStyle.Fill;
        _userList.FlowDirection = FlowDirection.TopDown;
        _userList.WrapContents = false;
        _userList.AutoScroll = true;
        _userList.Resize += (_, _) => ResizeUserButtons();

        column.Controls.Add(_userList);
        column.Controls.Add(CreateLabel(UiText.SelectUserPrompt, HmiTheme.CardTitleFont, HmiTheme.TextSecondary, LabelHeight));
        return column;
    }

    private Control CreateCredentialColumn()
    {
        var column = new Panel { Dock = DockStyle.Fill, Padding = new Padding(HmiTheme.Spacing, 0, 0, 0) };

        ConfigureLabel(_selectedUserLabel, HmiTheme.StationTitleFont, HmiTheme.TextPrimary, LabelHeight + 8);
        ConfigureLabel(_hintLabel, HmiTheme.BannerFont, HmiTheme.TextSecondary, LabelHeight);
        ConfigureLabel(_messageLabel, HmiTheme.CaptionBoldFont, HmiTheme.Abnormal, LabelHeight);
        _messageLabel.Dock = DockStyle.Bottom;

        ConfigureLabel(_pinDisplay, HmiTheme.StationTitleFont, HmiTheme.TextPrimary, PinDisplayHeight);
        _pinDisplay.TextAlign = ContentAlignment.MiddleCenter;
        _pinPanel.Controls.Add(_keypad);
        _pinPanel.Controls.Add(_pinDisplay);

        _passwordBox.Dock = DockStyle.Top;
        _passwordBox.UseSystemPasswordChar = true;
        _passwordBox.Font = HmiTheme.StationTitleFont;
        _passwordBox.MaxLength = CredentialRules.MaxPasswordLength;
        _passwordPanel.Controls.Add(_passwordBox);

        // Dock sırası: sonra eklenen dışta yerleşir. Yukarıdan aşağı: kullanıcı, ipucu, giriş alanı,
        // mesaj, giriş düğmesi.
        column.Controls.Add(_pinPanel);
        column.Controls.Add(_passwordPanel);
        column.Controls.Add(_messageLabel);
        column.Controls.Add(_signInButton);
        column.Controls.Add(_hintLabel);
        column.Controls.Add(_selectedUserLabel);
        return column;
    }

    private void ShowUsers(IReadOnlyList<UserSummary> users)
    {
        _userList.SuspendLayout();

        foreach (HmiButton oldButton in _userButtons)
        {
            _userList.Controls.Remove(oldButton);
            oldButton.Dispose();
        }

        _userButtons.Clear();

        foreach (UserSummary user in users)
        {
            var button = new HmiButton
            {
                Text = UiText.SignInUserButton(user.DisplayName, user.Role, _snapshot.FindMachineCode(user.AssignedMachineId)),
                Dock = DockStyle.None,
                Height = UserButtonHeight,
                Font = HmiTheme.BannerBoldFont,
                Tag = user,
            };

            button.Click += (_, _) => SelectUser(user);
            _userButtons.Add(button);
            _userList.Controls.Add(button);
        }

        _userList.ResumeLayout();
        ResizeUserButtons();

        if (users.Count == 0)
        {
            ShowMessage(UiText.NoUsersToSignIn, isError: true);
        }
    }

    private void ResizeUserButtons()
    {
        int width = Math.Max(0, _userList.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 8);

        foreach (HmiButton button in _userButtons)
        {
            button.Width = width;
        }
    }

    private void SelectUser(UserSummary? user)
    {
        _selectedUser = user;
        _keypad.Clear();
        _passwordBox.Clear();
        ShowMessage(string.Empty, isError: false);

        foreach (HmiButton button in _userButtons)
        {
            button.IsSelected = ReferenceEquals(button.Tag, user);
        }

        _selectedUserLabel.Text = user?.DisplayName ?? UiText.NoUserSelected;
        _hintLabel.Text = user is null ? string.Empty : user.UsesPin ? UiText.EnterPin : UiText.EnterPassword;
        _pinPanel.Visible = user is { UsesPin: true };
        _passwordPanel.Visible = user is { UsesPin: false };
        UpdateControls();

        if (user is { UsesPin: false })
        {
            _passwordBox.Focus();
        }
    }

    private async Task SignInAsync()
    {
        if (_isBusy || _selectedUser is not { } user)
        {
            return;
        }

        string secret = user.UsesPin ? _keypad.Value : _passwordBox.Text;

        if (secret.Length == 0)
        {
            return;
        }

        _isBusy = true;
        UpdateControls();
        ShowMessage(UiText.SigningIn, isError: false);

        try
        {
            Result result = await _presenter.SignInAsync(user.UserName, secret, CancellationToken.None);

            if (result.IsSuccess)
            {
                SelectUser(null);
                SignedIn?.Invoke(this, EventArgs.Empty);
                return;
            }

            ShowMessage(UiText.DescribeUserError(result.Error), isError: true);
        }
        catch (Exception)
        {
            ShowMessage(UiText.SaveFailed, isError: true);
        }
        finally
        {
            _isBusy = false;
            _keypad.Clear();
            _passwordBox.Clear();
            UpdateControls();
        }
    }

    private void UpdatePinDisplay()
    {
        _pinDisplay.Text = UiText.PinMask(_keypad.Value.Length, CredentialRules.MaxPinLength);
        UpdateControls();
    }

    private void UpdateControls()
    {
        _signInButton.Enabled = !_isBusy && _selectedUser is not null;
        _keypad.Enabled = !_isBusy;
        _passwordBox.Enabled = !_isBusy;

        foreach (HmiButton button in _userButtons)
        {
            button.Enabled = !_isBusy;
        }
    }

    private void ShowMessage(string message, bool isError)
    {
        _messageLabel.Text = message;
        _messageLabel.ForeColor = isError ? HmiTheme.Abnormal : HmiTheme.TextSecondary;
    }

    private static Label CreateLabel(string text, Font font, Color color, int height)
    {
        var label = new Label { Text = text };
        ConfigureLabel(label, font, color, height);
        return label;
    }

    private static void ConfigureLabel(Label label, Font font, Color color, int height)
    {
        label.Dock = DockStyle.Top;
        label.Height = height;
        label.Font = font;
        label.ForeColor = color;
        label.TextAlign = ContentAlignment.MiddleLeft;
        label.AutoEllipsis = true;
    }
}
