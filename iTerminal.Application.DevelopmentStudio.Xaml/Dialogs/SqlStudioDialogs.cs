using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.DevelopmentStudio.Workloads.Sql.Model;
using iTerminal.Application.DevelopmentStudio.Xaml.Models;
using iTerminal.Application.Services;
using iTerminal.Presentation.Xaml.Dialogs;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Dialogs;

/// <summary>
/// The SQL studio, after SSMS: the Object Explorer on the left (connections, databases, tables, views, procedures, functions and
/// their columns, indexes and keys), query windows with an editor, the results and the messages on the right. Its layout is in
/// <c>SqlStudioDialog.xaml</c>.
/// </summary>
public sealed partial class SqlStudioDialog : XamlDialog
{
    private readonly IThemeService _theme;
    private readonly IServiceProvider _services;

    /// <summary>The window the editor shows, so a switch of windows saves the text of the one it leaves.</summary>
    private SqlQueryWindow? _shown;

    public SqlStudioDialog(IThemeService themeService, IServiceProvider services, SqlStudioModel model)
        : base("SQL studio", themeService)
    {
        _theme = themeService;
        _services = services;
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        ShowWindow();
    }

    public SqlStudioModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => Explorer;

    protected override Size? PreferredSize => Parent is null ? null : Parent.ViewSize;

    public override void OnIdle()
    {
        if (!ReferenceEquals(_shown, ViewModel.ActiveWindow))
        {
            // The editor still holds the window it left: its text is saved before the new window is loaded.
            ShowWindow();
        }

        ViewModel.Tick();
        base.OnIdle();
    }

    public override void Close()
    {
        SaveEditorText();
        ViewModel.Dispose();
        base.Close();
    }

    /// <summary>Loads the active window's text into the editor, after saving the text of the window it replaces.</summary>
    private void ShowWindow()
    {
        if (_shown is not null)
        {
            _shown.Text = EditorText();
        }

        _shown = ViewModel.ActiveWindow;
        var lines = new ConcurrentList<string>();
        lines.ReplaceAll(_shown.Text.ReplaceLineEndings("\n").Split('\n'));
        Editor.TextModel.Lines = lines;
        Editor.TextModel.TriggerPropertyChanged();
    }

    private void SaveEditorText()
    {
        if (_shown is not null)
        {
            _shown.Text = EditorText();
            ViewModel.SetActiveText(_shown.Text);
        }
    }

    private string EditorText() => string.Join('\n', Editor.TextModel.Lines.AsArray());

    /// <summary>The SQL to run: the selection when there is one, else the whole window. Its line numbers count from its first line.</summary>
    private (string Text, int FirstLine) RunText() => Editor.HasSelection
        ? (Editor.SelectedText, 1)
        : (EditorText(), 1);

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType != KeyPressType.Down)
        {
            return await base.HandleKeyEventAsync(keyEvent);
        }

        if (keyEvent.Control && keyEvent.ConsoleKey is (ConsoleKey.PageUp or ConsoleKey.PageDown))
        {
            SaveEditorText();
            ViewModel.SwitchWindow(keyEvent.ConsoleKey == ConsoleKey.PageDown ? 1 : -1);
            return true;
        }

        if (keyEvent.Control || keyEvent.Alt)
        {
            return await base.HandleKeyEventAsync(keyEvent);
        }

        switch (keyEvent.ConsoleKey)
        {
            case ConsoleKey.F5 when keyEvent.Shift:
                ViewModel.CancelRun();
                return true;
            case ConsoleKey.F5:
                SaveEditorText();
                var (text, first) = RunText();
                ViewModel.Execute(text, first);
                return true;
            case ConsoleKey.F6:
                SaveEditorText();
                var (planText, planFirst) = RunText();
                ViewModel.ExecutionPlan(planText, planFirst);
                return true;
            case ConsoleKey.F7:
                SaveEditorText();
                ViewModel.NewWindow();
                return true;
            case ConsoleKey.F8:
                ViewModel.CloseActiveWindow();
                return true;
            case ConsoleKey.F9:
                await ShowDialogAsync(new SqlConnectDialog(_theme, _services, new SqlConnectModel(), ViewModel));
                return true;
            case ConsoleKey.F10:
                ViewModel.Disconnect();
                return true;
            case ConsoleKey.F11:
                ViewModel.ExportResults(ExportFolder());
                return true;
            case ConsoleKey.F12:
                ViewModel.ToggleHistory();
                return true;
        }

        if (Explorer.IsFocused)
        {
            return await HandleExplorerKeyAsync(keyEvent);
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }

    /// <summary>The explorer's keys: Enter opens or expands, Right and Left expand and collapse, and a letter scripts the object.</summary>
    private async Task<bool> HandleExplorerKeyAsync(KeyEvent keyEvent)
    {
        SqlExplorerRow? row = ViewModel.Row;
        if (keyEvent.ConsoleKey == ConsoleKey.Enter && row is { Node: { Kind: SqlNodeKind.Connection, Profile: { } profile } } connection && !IsConnected(connection))
        {
            await ShowDialogAsync(new SqlConnectDialog(_theme, _services, new SqlConnectModel(profile), ViewModel));
            return true;
        }

        if (keyEvent.ConsoleKey is ConsoleKey.Enter or ConsoleKey.RightArrow)
        {
            if (row is { Node.Expandable: true, Node.Expanded: false }) ViewModel.Toggle(row);
            return true;
        }

        if (keyEvent.ConsoleKey == ConsoleKey.LeftArrow)
        {
            if (row is { Node.Expanded: true }) ViewModel.Toggle(row);
            return true;
        }

        if (row is null) return await base.HandleKeyEventAsync(keyEvent);
        char key = char.ToLowerInvariant(keyEvent.KeyChar);
        SqlScriptKind? script = key switch
        {
            's' => SqlScriptKind.Select,
            'c' => SqlScriptKind.Create,
            'i' => SqlScriptKind.Insert,
            'u' => SqlScriptKind.Update,
            'd' => SqlScriptKind.Delete,
            'x' => SqlScriptKind.Drop,
            'e' => SqlScriptKind.Execute,
            _ => null,
        };
        if (script is { } kind && row.Node.Item is not null)
        {
            ViewModel.Script(row, kind);
            return true;
        }

        if (key == 'r')
        {
            ViewModel.Refresh(row);
            return true;
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }

    private bool IsConnected(SqlExplorerRow row) => ViewModel.Rows.Any(other => ReferenceEquals(other.Node, row.Node) && other.Node.Loaded);

    /// <summary>The folder the exports go to: the Documents folder's <c>iTerminal SQL exports</c>, or the temporary folder when there is none.</summary>
    private static string ExportFolder()
    {
        string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        return Path.Combine(string.IsNullOrEmpty(documents) ? Path.GetTempPath() : documents, "iTerminal SQL exports");
    }
}

/// <summary>The connection form: a new connection, or a saved one to connect again. Its layout is in <c>SqlConnectDialog.xaml</c>.</summary>
public sealed partial class SqlConnectDialog : FormXamlDialog
{
    private readonly SqlStudioModel _studio;

    public SqlConnectDialog(IThemeService themeService, IServiceProvider services, SqlConnectModel model, SqlStudioModel studio)
        : base("Connect to a database", themeService)
    {
        _studio = studio;
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public SqlConnectModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => NameBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(72, Parent.ViewSize.Width), Math.Min(16, Parent.ViewSize.Height));

    public override bool Accept()
    {
        if (ViewModel.Profile() is not { } profile)
        {
            return false;
        }

        // The password is for this connection only: the profile saved on success holds none.
        _studio.Connect(profile, profile.IntegratedSecurity ? null : SecretBox.Text ?? string.Empty);
        return true;
    }
}
