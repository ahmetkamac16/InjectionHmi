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
/// Kullanıcı yönetimi (yalnızca yönetici): kullanıcı listesi, aktif/pasif yapma, PIN/parola
/// sıfırlama, demo kullanıcıları ve yeni kullanıcı ekleme.
/// </summary>
internal sealed class UserAdministrationScreen : UserControl, IHmiScreen
{
    private const int FormColumnWidth = 380;
    private const int ToolbarHeight = HmiButton.CompactHeight + (2 * HmiTheme.SpacingSmall);
    private const int ToolbarButtonWidth = 200;
    private const int LabelHeight = 24;
    private const int MessageHeight = 48;

    private static readonly UserRole[] _roles = Enum.GetValues<UserRole>();

    private readonly UserAdministrationPresenter _presenter;
    private readonly ListView _userList = new();
    private readonly TextBox _userNameBox = new();
    private readonly TextBox _displayNameBox = new();
    private readonly ComboBox _roleBox = new();
    private readonly ComboBox _machineBox = new();
    private readonly TextBox _secretBox = new();
    private readonly TextBox _secretAgainBox = new();
    private readonly Label _messageLabel = new();
    private readonly HmiButton _addButton = new() { Text = UiText.AddUserButton, Dock = DockStyle.Bottom };
    private readonly HmiButton _toggleActiveButton = HmiButton.CreateCompact(UiText.ToggleActiveButton, ToolbarButtonWidth);
    private readonly HmiButton _resetSecretButton = HmiButton.CreateCompact(UiText.ResetSecretButton, ToolbarButtonWidth);
    private readonly HmiButton _demoUsersButton = HmiButton.CreateCompact(UiText.CreateDemoUsersButton, ToolbarButtonWidth);

    private HmiSnapshot _snapshot = HmiSnapshot.Empty;
    private int _machineCountInBox = -1;
    private bool _isBusy;

    public UserAdministrationScreen(UserAdministrationPresenter presenter)
    {
        ArgumentNullException.ThrowIfNull(presenter);
        _presenter = presenter;

        BackColor = HmiTheme.Background;
        Padding = new Padding(HmiTheme.Spacing / 2);

        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = HmiTheme.Background };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, FormColumnWidth));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        body.Controls.Add(CreateListCard(), 0, 0);
        body.Controls.Add(CreateFormCard(), 1, 0);
        Controls.Add(body);

        _toggleActiveButton.Click += async (_, _) => await ToggleActiveAsync();
        _resetSecretButton.Click += async (_, _) => await ResetSecretAsync();
        _demoUsersButton.Click += async (_, _) => await CreateDemoUsersAsync();
        _addButton.Click += async (_, _) => await AddUserAsync();
        _roleBox.SelectedIndexChanged += (_, _) => UpdateMachineBox();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Control View => this;

    public void ShowSnapshot(HmiSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _snapshot = snapshot;

        if (_machineCountInBox != snapshot.Machines.Count)
        {
            _machineCountInBox = snapshot.Machines.Count;
            _machineBox.Items.Clear();

            foreach (MachineSnapshot machine in snapshot.Machines.OrderBy(machine => machine.Code, StringComparer.Ordinal))
            {
                _machineBox.Items.Add(new MachineItem(machine.Id, machine.Code));
            }

            if (_machineBox.Items.Count > 0)
            {
                _machineBox.SelectedIndex = 0;
            }
        }
    }

    public Task PrepareAsync()
    {
        ShowMessage(string.Empty, isError: false);
        return ReloadUsersAsync();
    }

    private CardPanel CreateListCard()
    {
        var card = new CardPanel { Dock = DockStyle.Fill, Title = UiText.UserAdministrationTitle, Margin = new Padding(HmiTheme.Spacing / 2) };

        _userList.Dock = DockStyle.Fill;
        _userList.View = System.Windows.Forms.View.Details;
        _userList.FullRowSelect = true;
        _userList.MultiSelect = false;
        _userList.HideSelection = false;
        _userList.BorderStyle = BorderStyle.None;
        _userList.BackColor = HmiTheme.Surface;
        _userList.Font = HmiTheme.BannerFont;
        _userList.Columns.Add(UiText.UserColumnUserName, 150);
        _userList.Columns.Add(UiText.UserColumnDisplayName, 220);
        _userList.Columns.Add(UiText.UserColumnRole, 140);
        _userList.Columns.Add(UiText.UserColumnMachine, 90);
        _userList.Columns.Add(UiText.UserColumnStatus, 90);
        _userList.Columns.Add(UiText.UserColumnLastLogin, 140);

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = ToolbarHeight,
            Padding = new Padding(0, HmiTheme.SpacingSmall, 0, 0),
            BackColor = HmiTheme.Surface,
        };

        toolbar.Controls.Add(_toggleActiveButton);
        toolbar.Controls.Add(_resetSecretButton);
        toolbar.Controls.Add(_demoUsersButton);

        card.Controls.Add(_userList);
        card.Controls.Add(toolbar);
        return card;
    }

    private CardPanel CreateFormCard()
    {
        var card = new CardPanel { Dock = DockStyle.Fill, Title = UiText.NewUserTitle, Margin = new Padding(HmiTheme.Spacing / 2) };

        _roleBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _machineBox.DropDownStyle = ComboBoxStyle.DropDownList;

        foreach (UserRole role in _roles)
        {
            _roleBox.Items.Add(UiText.DescribeRole(role));
        }

        _roleBox.SelectedIndex = 0;

        _messageLabel.Dock = DockStyle.Bottom;
        _messageLabel.Height = MessageHeight;
        _messageLabel.Font = HmiTheme.CaptionBoldFont;

        // Dock sırası: sonra eklenen dışta yerleşir; alanlar aşağıdan yukarı eklenir.
        card.Controls.Add(_messageLabel);
        card.Controls.Add(_addButton);
        AddField(card, UiText.FieldSecretAgain, _secretAgainBox);
        AddField(card, UiText.FieldSecret, _secretBox);
        AddField(card, UiText.FieldMachine, _machineBox);
        AddField(card, UiText.FieldRole, _roleBox);
        AddField(card, UiText.FieldDisplayName, _displayNameBox);
        AddField(card, UiText.FieldUserName, _userNameBox);

        _secretBox.UseSystemPasswordChar = true;
        _secretAgainBox.UseSystemPasswordChar = true;
        _userNameBox.MaxLength = CredentialRules.MaxUserNameLength;
        _displayNameBox.MaxLength = CredentialRules.MaxDisplayNameLength;
        _secretBox.MaxLength = CredentialRules.MaxPasswordLength;
        _secretAgainBox.MaxLength = CredentialRules.MaxPasswordLength;

        UpdateMachineBox();
        return card;
    }

    private static void AddField(Control parent, string label, Control input)
    {
        input.Dock = DockStyle.Top;
        input.Font = HmiTheme.StationTextFont;

        parent.Controls.Add(input);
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

    private UserRole SelectedRole => _roles[Math.Max(0, _roleBox.SelectedIndex)];

    private UserSummary? SelectedUser =>
        _userList.SelectedItems.Count == 1 ? _userList.SelectedItems[0].Tag as UserSummary : null;

    private void UpdateMachineBox() => _machineBox.Enabled = SelectedRole == UserRole.Operator;

    private async Task ReloadUsersAsync()
    {
        try
        {
            IReadOnlyList<UserSummary> users = await _presenter.GetUsersAsync(CancellationToken.None);
            int? selectedId = SelectedUser?.Id;

            _userList.BeginUpdate();
            _userList.Items.Clear();

            for (int index = 0; index < users.Count; index++)
            {
                UserSummary user = users[index];
                var item = new ListViewItem(user.UserName)
                {
                    Tag = user,
                    ForeColor = user.IsActive ? HmiTheme.TextPrimary : HmiTheme.TextMuted,
                    BackColor = index % 2 == 1 ? HmiTheme.SurfaceAlternate : HmiTheme.Surface,
                    Selected = user.Id == selectedId,
                };

                item.SubItems.Add(user.DisplayName);
                item.SubItems.Add(UiText.DescribeRole(user.Role));
                item.SubItems.Add(_snapshot.FindMachineCode(user.AssignedMachineId) ?? UiText.NoValue);
                item.SubItems.Add(UiText.DescribeUserStatus(user.IsActive, user.IsLockedOut));
                item.SubItems.Add(user.LastLoginAt is { } lastLogin
                    ? ValueFormatter.FormatShortLocalTime(lastLogin)
                    : UiText.NoValue);
                _userList.Items.Add(item);
            }

            _userList.EndUpdate();
        }
        catch (Exception)
        {
            ShowMessage(UiText.SaveFailed, isError: true);
        }
    }

    private async Task AddUserAsync()
    {
        if (_secretBox.Text != _secretAgainBox.Text)
        {
            ShowMessage(UiText.SecretsDoNotMatch, isError: true);
            return;
        }

        UserRole role = SelectedRole;
        int? machineId = role == UserRole.Operator && _machineBox.SelectedItem is MachineItem machine ? machine.Id : null;
        var user = new NewUser(_userNameBox.Text.Trim(), _displayNameBox.Text, role, machineId, _secretBox.Text);

        bool isSuccess = await RunAsync(() => _presenter.CreateUserAsync(user, CancellationToken.None), UiText.UserAdded);

        if (isSuccess)
        {
            _userNameBox.Clear();
            _displayNameBox.Clear();
            _secretBox.Clear();
            _secretAgainBox.Clear();
        }
    }

    private async Task ToggleActiveAsync()
    {
        if (SelectedUser is not { } user)
        {
            ShowMessage(UiText.SelectUserFirst, isError: true);
            return;
        }

        await RunAsync(() => _presenter.SetActiveAsync(user.Id, !user.IsActive, CancellationToken.None), UiText.UserUpdated);
    }

    private async Task ResetSecretAsync()
    {
        if (SelectedUser is not { } user)
        {
            ShowMessage(UiText.SelectUserFirst, isError: true);
            return;
        }

        string[] labels = user.UsesPin
            ? [UiText.FieldPin, UiText.FieldPinAgain]
            : [UiText.FieldPassword, UiText.FieldPasswordAgain];

        using var dialog = new SecretPromptDialog(UiText.ResetSecretTitle(user.UserName), description: null, labels);

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        IReadOnlyList<string> values = dialog.Values;

        if (values[0] != values[1])
        {
            ShowMessage(UiText.SecretsDoNotMatch, isError: true);
            return;
        }

        await RunAsync(() => _presenter.ResetCredentialAsync(user.Id, values[0], CancellationToken.None), UiText.SecretReset);
    }

    private async Task CreateDemoUsersAsync()
    {
        using var dialog = new SecretPromptDialog(
            UiText.CreateDemoUsersButton,
            UiText.DemoUsersDescription,
            [UiText.FieldPin, UiText.FieldPinAgain, UiText.FieldPassword, UiText.FieldPasswordAgain]);

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        IReadOnlyList<string> values = dialog.Values;

        if (values[0] != values[1] || values[2] != values[3])
        {
            ShowMessage(UiText.SecretsDoNotMatch, isError: true);
            return;
        }

        if (_isBusy)
        {
            return;
        }

        SetBusy(true);

        try
        {
            Result<int> result = await _presenter.CreateDemoUsersAsync(values[0], values[2], CancellationToken.None);
            ShowMessage(
                result.IsSuccess ? UiText.DemoUsersCreated(result.Value) : UiText.DescribeUserError(result.Error),
                isError: result.IsFailure);
        }
        catch (Exception)
        {
            ShowMessage(UiText.SaveFailed, isError: true);
        }
        finally
        {
            SetBusy(false);
        }

        await ReloadUsersAsync();
    }

    /// <summary>Komutu çalıştırır, sonucu mesaj olarak gösterir ve listeyi yeniler.</summary>
    private async Task<bool> RunAsync(Func<Task<Result>> command, string successMessage)
    {
        if (_isBusy)
        {
            return false;
        }

        SetBusy(true);
        bool isSuccess = false;

        try
        {
            Result result = await command();
            isSuccess = result.IsSuccess;
            ShowMessage(isSuccess ? successMessage : UiText.DescribeUserError(result.Error), isError: !isSuccess);
        }
        catch (Exception)
        {
            ShowMessage(UiText.SaveFailed, isError: true);
        }
        finally
        {
            SetBusy(false);
        }

        await ReloadUsersAsync();
        return isSuccess;
    }

    private void SetBusy(bool isBusy)
    {
        _isBusy = isBusy;
        _addButton.Enabled = !isBusy;
        _toggleActiveButton.Enabled = !isBusy;
        _resetSecretButton.Enabled = !isBusy;
        _demoUsersButton.Enabled = !isBusy;
    }

    private void ShowMessage(string message, bool isError)
    {
        _messageLabel.Text = message;
        _messageLabel.ForeColor = isError ? HmiTheme.Abnormal : HmiTheme.TextSecondary;
    }

    private sealed record MachineItem(int Id, string Code)
    {
        public override string ToString() => Code;
    }
}
