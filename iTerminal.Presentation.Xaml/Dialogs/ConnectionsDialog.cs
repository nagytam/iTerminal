using iConsole.Controls;
using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Domain.Model.Network;
using iTerminal.Domain.Model.Remote;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Alt+F2: the connection manager, one window that shows the list or the form of the connection being edited. The form's fields are in
/// <c>ConnectionsDialog.xaml</c>.
/// </summary>
public sealed partial class ConnectionsDialog : XamlDialog
{
    private const int FormRows = 13;

    private readonly Action<string> _browse;
    private readonly FormPanel _form;
    private RemoteConnection? _editing;
    private ConnectionValues? _baseline;
    private bool _isEditing;
    private bool _confirmDiscard;

    public ConnectionsDialog(IThemeService themeService, IServiceProvider services, ConnectionsModel model, Action<string> browse)
        : base(UiText.Get("Dialog.RemoteConnections", "Remote connections"), themeService)
    {
        ViewModel = model;
        _browse = browse;
        InitializeComponent(services, ViewModel);
        View.Model = model;
        TypeBox.Options = [.. ConnectionsModel.Types.Select(type => type.Label)];
        TransportBox.Options = ["WinRM (Windows)", "SSH (PowerShell 7)"];
        TlsBox.Options = [UiText.Get("Remote.Auto", "Automatic"), "Explicit TLS", "Implicit TLS", UiText.Get("Remote.NoTls", "None")];
        DataBox.Options = [UiText.Get("Remote.Auto", "Automatic"), UiText.Get("Remote.Passive", "Passive"), UiText.Get("Remote.Active", "Active")];
        TlsBox.ValueChanged += (_, _) => UpdateFormFields();
        TypeBox.ValueChanged += (_, _) => UpdateFormFields();
        TransportBox.ValueChanged += (_, _) => UpdateFormFields();
        // The markup declares the fields; the form lays them out beside their captions, and is on the dialog only while one is edited.
        _form = new FormPanel(themeService);
        foreach (var (key, english, field) in new (string, string, IControl)[]
        {
            ("Remote.FieldName", "Name", NameBox), ("Remote.FieldType", "Type", TypeBox), ("Remote.FieldHost", "Host", HostBox),
            ("Remote.FieldPort", "Port", PortBox), ("Remote.FieldUser", "User", UserBox), ("Remote.FieldKeyFile", "Key file", KeyBox),
            ("Remote.FieldTransport", "Transport", TransportBox), ("Remote.FieldNotes", "Notes", NotesBox),
            ("Remote.FieldPassword", "Password", SecretBox), ("Remote.FieldFolder", "Folder", PathBox),
            ("Remote.FieldSecurity", "Security", TlsBox), ("Remote.FieldData", "Data", DataBox), ("Remote.FieldRegion", "Region", RegionBox),
        })
        {
            Fields.Remove(field);
            _form.AddField(UiText.Get(key, english), field);
        }
        ((StackPanel)Root!).Remove(Fields);
    }

    public ConnectionsModel ViewModel { get; }

    protected override Size? PreferredSize => new Size(84, 24);

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        LayoutForm();
    }

    private void LayoutForm()
    {
        _form.Position = new Position(2, 3);
        _form.ViewSize = new Size(Math.Max(1, ViewSize.Width - 4), FormRows);
        _form.OnInitializeLayout();
    }

    public override void OnIdle()
    {
        if (ViewModel.Tick())
        {
            StateHasChanged();
        }
        base.OnIdle();
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        if (_isEditing)
        {
            if (_confirmDiscard)
            {
                yield return ("Y", UiText.Get("DialogHint.DiscardChanges", "Discard the changes"));
                yield return ("Any other key", UiText.Get("DialogHint.KeepEditing", "Keep editing"));
                yield break;
            }
            yield return ("Ctrl+S / Enter", UiText.Get("DialogHint.SaveConnection", "Save the connection"));
            yield return ("Tab / Shift+Tab", UiText.Get("DialogHint.MoveBetweenFields", "Move between the fields"));
            yield return ("Left/Right", UiText.Get("Hint.ChoosePreviousNextSegment", "Choose the previous or next segment"));
            yield return ("Esc", UiText.Get("DialogHint.BackToList", "Back to the list"));
            yield break;
        }
        if (ViewModel.IsAsking)
        {
            // Only y deletes: D and Delete ask again, so the hint names the one key that answers yes.
            yield return ("Y", UiText.Get("DialogHint.DeleteConnection", "Delete the connection"));
            yield return ("Any other key", UiText.Get("DialogHint.KeepConnection", "Keep the connection"));
            yield break;
        }
        yield return ("Up/Down", UiText.Get("DialogHint.ChooseConnection", "Choose a connection"));
        yield return ("Enter", UiText.Get("DialogHint.ConnectLentTerminal", "Connect on the lent terminal"));
        yield return ("N", UiText.Get("DialogHint.AddConnection", "Add a connection"));
        yield return ("E", UiText.Get("DialogHint.EditConnection", "Edit the connection"));
        yield return ("D/Delete", UiText.Get("DialogHint.DeleteConnectionAsks", "Delete the connection (asks first)"));
        yield return ("B", UiText.Get("DialogHint.BrowseConnection", "Browse the connection in a panel"));
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && (_isEditing ? HandleEditKey(keyEvent) : HandleListKey(keyEvent)))
        {
            StateHasChanged();
            return true;
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    public override async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        if (!_isEditing && !ViewModel.IsAsking && ViewModel.List.Count > 0)
        {
            if (mouseEvent.WheelDelta != 0 && AbsoluteBoundRect.Contains(mouseEvent.Position))
            {
                ViewModel.Move(mouseEvent.WheelDelta > 0 ? -3 : 3);
                StateHasChanged();
                return true;
            }
            if (mouseEvent.LeftClicked && View.RowAt(mouseEvent.Position) is { } row)
            {
                ViewModel.Move(row - ViewModel.Cursor);
                StateHasChanged();
                return true;
            }
        }
        return await base.HandleMouseEventAsync(mouseEvent);
    }

    private bool HandleListKey(KeyEvent keyEvent)
    {
        var plain = !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift;
        var asking = ViewModel.IsAsking;
        // Only the keys that continue or answer the question keep it open; any other key cancels it.
        if (keyEvent.ConsoleKey != ConsoleKey.Delete && char.ToLowerInvariant(keyEvent.KeyChar) is not ('d' or 'y'))
        {
            ViewModel.CancelDelete();
        }
        switch (keyEvent.ConsoleKey)
        {
            case ConsoleKey.UpArrow when plain:
                ViewModel.Move(-1);
                return true;
            case ConsoleKey.DownArrow when plain:
                ViewModel.Move(1);
                return true;
            case ConsoleKey.PageUp when plain:
                ViewModel.Move(-ConnectionsModel.ListRows);
                return true;
            case ConsoleKey.PageDown when plain:
                ViewModel.Move(ConnectionsModel.ListRows);
                return true;
            case ConsoleKey.Home:
                ViewModel.Move(-ViewModel.List.Count);
                return true;
            case ConsoleKey.End:
                ViewModel.Move(ViewModel.List.Count);
                return true;
            case ConsoleKey.Enter when plain:
                // A file drive has no shell behind it: Enter does what B does.
                if (ViewModel.Selected is { IsFileDrive: true })
                {
                    Browse();
                }
                else
                {
                    ViewModel.Connect();
                }
                return true;
            case ConsoleKey.Delete when plain:
                ViewModel.AskDelete();
                return true;
        }
        if (!plain)
        {
            return false;
        }
        switch (char.ToLowerInvariant(keyEvent.KeyChar))
        {
            case 'n':
                OpenEdit(null);
                return true;
            case 'e':
                if (ViewModel.Selected is { } selected)
                {
                    OpenEdit(selected);
                }
                return true;
            case 'd':
                ViewModel.AskDelete();
                return true;
            case 'y' when asking:
                ViewModel.Delete();
                return true;
            case 'b':
                Browse();
                return true;
        }
        return false;
    }

    private void Browse()
    {
        if (ViewModel.Browse() is { } url)
        {
            Close();
            _browse(url);
        }
    }

    private bool HandleEditKey(KeyEvent keyEvent)
    {
        var plain = !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift;
        if (_confirmDiscard)
        {
            // Only y throws the edit away; any other key answers "no" and is not typed into a field.
            _confirmDiscard = false;
            if (plain && char.ToLowerInvariant(keyEvent.KeyChar) == 'y')
            {
                LeaveEdit();
                ViewModel.SetStatus(string.Empty, false);
            }
            else
            {
                ViewModel.SetStatus(EditHint(), false);
            }
            return true;
        }
        if (keyEvent.ConsoleKey == ConsoleKey.Escape && plain)
        {
            if (Values() != _baseline)
            {
                _confirmDiscard = true;
                ViewModel.SetStatus(ConnectionsModel.Say("Remote.Status.ConfirmDiscard", "Discard the changes? Press y to discard, anything else keeps editing."), true);
            }
            else
            {
                LeaveEdit();
                ViewModel.SetStatus(string.Empty, false);
            }
            return true;
        }
        if ((keyEvent.Control && keyEvent.ConsoleKey == ConsoleKey.S) || (keyEvent.ConsoleKey == ConsoleKey.Enter && !keyEvent.Control && !keyEvent.Alt))
        {
            Save();
            return true;
        }
        return false;
    }

    private string EditHint() => _editing is null
        ? UiText.Get("Remote.EditHintNew", "A new connection. Enter or Ctrl+S saves it, Esc goes back.")
        : UiText.Get("Remote.EditHint", "Enter or Ctrl+S saves, Esc goes back.");

    private void OpenEdit(RemoteConnection? connection)
    {
        _editing = connection;
        var values = ConnectionsModel.ValuesOf(connection);
        SetBox(NameBox, values.Name);
        TypeBox.SelectedIndex = values.Type;
        SetBox(HostBox, values.Host);
        SetBox(PortBox, values.Port);
        SetBox(UserBox, values.User);
        SetBox(KeyBox, values.KeyFile);
        TransportBox.SelectedIndex = values.Transport;
        SetBox(NotesBox, values.Notes);
        SecretBox.Text = string.Empty;
        SetBox(PathBox, values.Folder);
        TlsBox.SelectedIndex = values.Tls;
        DataBox.SelectedIndex = values.Data;
        SetBox(RegionBox, values.Region);
        UpdateFormFields();
        _baseline = Values();
        _confirmDiscard = false;
        _isEditing = true;
        View.FormHeading = _editing is null ? UiText.Get("Remote.NewConnection", "New connection") : UiText.Get("Remote.EditConnection", "Edit connection");
        // RemoveControl leaves Parent set, so it cannot tell whether the form is still attached.
        if (!Controls.AsArray().Contains(_form))
        {
            AddControl(_form);
        }
        // A form attached after the dialog was shown is given its layer, its layout and its visibility by hand.
        _form.OnInitializeZOrder();
        LayoutForm();
        _form.IsVisible = true;
        foreach (var field in _form.Controls.AsArray())
        {
            field.IsVisible = true;
        }
        NameBox.SetFocus();
        ViewModel.SetStatus(EditHint(), false);
    }

    private static void SetBox(TextBox box, string text)
    {
        box.Text = text;
        box.Select(text.Length, 0);
    }

    private ConnectionValues Values() => new(NameBox.Text ?? string.Empty, TypeBox.SelectedIndex, HostBox.Text ?? string.Empty, PortBox.Text ?? string.Empty,
        UserBox.Text ?? string.Empty, KeyBox.Text ?? string.Empty, TransportBox.SelectedIndex, NotesBox.Text ?? string.Empty,
        SecretBox.Text ?? string.Empty, PathBox.Text ?? string.Empty, TlsBox.SelectedIndex, DataBox.SelectedIndex, RegionBox.Text ?? string.Empty);

    /// <summary>What the type decides: a field that does not apply is dimmed and skipped by Tab; it keeps its text.</summary>
    private void UpdateFormFields()
    {
        var protocol = ConnectionsModel.Types[Math.Clamp(TypeBox.SelectedIndex, 0, ConnectionsModel.Types.Count - 1)];
        var transport = TransportBox.SelectedIndex == 0 ? PowerShellTransport.WinRm : PowerShellTransport.Ssh;
        var fileDrive = RemoteConnection.IsFileProtocol(protocol.Protocol);
        var ftp = protocol.Protocol == RemoteProtocol.Ftp;
        var s3 = protocol.Protocol == RemoteProtocol.S3;
        PortBox.IsEnabled = protocol.Protocol is not (RemoteProtocol.Smb or RemoteProtocol.S3);
        TlsBox.IsEnabled = ftp;
        DataBox.IsEnabled = ftp;
        RegionBox.IsEnabled = s3;
        TransportBox.IsEnabled = protocol.Protocol == RemoteProtocol.PowerShell;
        KeyBox.IsEnabled = !fileDrive && (protocol.Protocol == RemoteProtocol.Ssh || transport == PowerShellTransport.Ssh);
        SecretBox.IsEnabled = fileDrive;
        PathBox.IsEnabled = fileDrive;
        var onlyFileDrives = UiText.Get("Remote.OnlyFileDrives", "only for file drives");
        SecretBox.Placeholder = !fileDrive ? onlyFileDrives
            : _editing?.HasSavedCredential == true ? UiText.Get("Remote.PasswordSaved", "(saved - type to replace)")
            : UiText.Get("Remote.PasswordNone", "(none: anonymous or asks nothing)");
        PathBox.Placeholder = protocol.Protocol switch
        {
            RemoteProtocol.Smb => UiText.Get("Remote.SharePlaceholder", "share or share/folder"),
            RemoteProtocol.S3 => UiText.Get("Remote.BucketPlaceholder", "bucket or bucket/prefix (empty: all buckets)"),
            _ => fileDrive ? string.Empty : onlyFileDrives,
        };
        HostBox.Placeholder = s3 ? UiText.Get("Remote.EndpointPlaceholder", "endpoint (empty: Amazon S3)") : string.Empty;
        var port = new RemoteConnection { Protocol = protocol.Protocol, Transport = transport, Secure = protocol.Secure, FtpTls = (FtpTlsMode)TlsBox.SelectedIndex }.DefaultPort;
        PortBox.Placeholder = PortBox.IsEnabled ? string.Format(UiText.Get("Remote.DefaultPort", "(default {0})"), port) : string.Empty;
        StateHasChanged();
    }

    private void Save()
    {
        if (ViewModel.Save(_editing, Values()) is { } fault)
        {
            IControl field = fault switch
            {
                nameof(ConnectionValues.Name) => NameBox,
                nameof(ConnectionValues.Host) => HostBox,
                nameof(ConnectionValues.Port) => PortBox,
                nameof(ConnectionValues.Folder) => PathBox,
                nameof(ConnectionValues.Password) => SecretBox,
                nameof(ConnectionValues.Region) => RegionBox,
                _ => UserBox,
            };
            field.SetFocus();
            return;
        }
        LeaveEdit();
    }

    private void LeaveEdit()
    {
        _isEditing = false;
        _confirmDiscard = false;
        View.FormHeading = null;
        RemoveControl(_form);
        SetFocus();
    }
}

/// <summary>One connection's fields. Its layout is in <c>ConnectionFormDialog.xaml</c>.</summary>
public sealed partial class ConnectionFormDialog : FormXamlDialog
{
    public ConnectionFormDialog(IThemeService themeService, IServiceProvider services, ConnectionFormModel model)
        : base("Connection", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public ConnectionFormModel ViewModel { get; }

    public Action<string>? Saved { get; set; }

    protected override iConsole.Controls.IControl? InitialFocus => NameBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(70, Parent.ViewSize.Width), Math.Min(12, Parent.ViewSize.Height));

    public override bool Accept()
    {
        if (ViewModel.Save(SecretBox.Text ?? string.Empty) is not { } id)
        {
            return false;
        }
        Saved?.Invoke(id);
        return true;
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        // Tab is moved by hand: in a dialog over a dialog it does not reach the fields by itself.
        if (keyEvent.KeyPressType == KeyPressType.Down && keyEvent.ConsoleKey == ConsoleKey.Tab && !keyEvent.Control && !keyEvent.Alt)
        {
            iConsole.Controls.IControl[] fields = [ProtocolBox, NameBox, HostBox, PortBox, UserBox, KeyBox, PathBox, SecretBox];
            var at = Array.FindIndex(fields, field => field.IsFocused);
            fields[(at + (keyEvent.Shift ? fields.Length - 1 : 1)) % fields.Length].SetFocus();
            return true;
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}
