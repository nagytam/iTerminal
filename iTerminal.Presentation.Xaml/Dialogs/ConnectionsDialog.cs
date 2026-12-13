using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Alt+F2: the connection manager. Its layout is in <c>ConnectionsDialog.xaml</c>.</summary>
public sealed partial class ConnectionsDialog : XamlDialog
{
    private readonly Action<string> _browse;
    private readonly Func<ConnectionRow?, ConnectionFormDialog> _form;

    public ConnectionsDialog(IThemeService themeService, IServiceProvider services, ConnectionsModel model,
        Func<ConnectionRow?, ConnectionFormDialog> form, Action<string> browse)
        : base("Connections", themeService)
    {
        ViewModel = model;
        _form = form;
        _browse = browse;
        InitializeComponent(services, ViewModel);
    }

    public ConnectionsModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => ConnectionList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(78, Parent.ViewSize.Width), Math.Min(16, Parent.ViewSize.Height));

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt && ConnectionList.IsFocused)
        {
            if (ViewModel.IsAsking)
            {
                ViewModel.Answer(char.ToLowerInvariant(keyEvent.KeyChar) == 'y');
                return true;
            }
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Enter when ViewModel.Current?.Connection.IsFileDrive == false:
                    ViewModel.Connect();
                    return true;
                case ConsoleKey.Enter or ConsoleKey.B:
                    if (ViewModel.Browse() is { } url)
                    {
                        Close();
                        _browse(url);
                    }
                    return true;
                case ConsoleKey.N:
                    await Edit(null);
                    return true;
                case ConsoleKey.E when ViewModel.Current is { } row:
                    await Edit(row);
                    return true;
                case ConsoleKey.D or ConsoleKey.Delete:
                    ViewModel.AskDelete();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    private async Task Edit(ConnectionRow? row)
    {
        var form = _form(row);
        form.Saved = id =>
        {
            ViewModel.Load(id);
            ConnectionList.SetFocus();
        };
        await ShowDialogAsync(form);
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
