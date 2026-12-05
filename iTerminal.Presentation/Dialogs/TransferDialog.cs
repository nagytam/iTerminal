using iTerminal.Presentation.Model;
using iTerminal.Domain.Model;
using iConsole.Extensions;
using iConsole.Localization;
using iConsole.Commands;
using iConsole.Controls;
using iConsole.Controls.Buttons;
using iConsole.Data;
using iConsole.Helper;
using iConsole.Interfaces;
using iConsole.Services;
using iTerminal.Presentation.Services;
using iTerminal.Application.Services;
using iTerminal.Presentation.Controls;
using iTerminal.Presentation.Model.Validations;

namespace iTerminal.Presentation.Dialogs;

/// <summary>
/// Base for the Copy and Move dialogs: a source label, a target path textbox with validation, an
/// overwrite checkbox, and a primary/cancel button row. The two dialogs differ only in the
/// operation name shown to the user and the <see cref="Command"/> the primary button runs.
/// </summary>
public abstract class TransferDialog : FormDialog
{
    readonly IContentModelService _contentModelService;
    private readonly string _operationName;

    public Url SourceUrl { get; set; } = null!;

    /// <summary>
    /// Everything the operation acts on: the marked rows of the source panel, or just
    /// <see cref="SourceUrl"/>. With more than one, <see cref="TargetUrl"/> is the folder they all
    /// go into, each under its own name (<see cref="TargetUrlFor"/>).
    /// </summary>
    public IReadOnlyList<Url> SourceUrls { get; set; } = [];

    /// <summary>True when several entries are copied or moved at once.</summary>
    public bool IsMultiple => SourceUrls.Count > 1;

    /// <summary>The panel the sources were taken from, set by the command that opens the dialog.</summary>
    public IContentModel? SourceModel { get; set; }
    public Url TargetUrl
    {
        get
        {
            var targetName = TextBoxTarget?.Text ?? string.Empty;
            if (Path.GetFileName(targetName) == targetName && BaseUrl is not null)
            {
                targetName = BaseUrl.Combine(targetName);
            }
            return targetName;
        }
        set
        {
            if (TextBoxTarget.Text != value)
            {
                TextBoxTarget.Text = value;
            }
        }
    }

    public TextBox TextBoxTarget { get; private set; }
    private CheckBox _checkBoxOverwrite { get; set; }
    public bool Overwrite => _checkBoxOverwrite.IsChecked;

    private CheckBox _checkBoxVerify { get; set; }
    private readonly ISettingsService? _settingsService;

    /// <summary>Ticked: every file is hashed at source and copy after it is copied, and a move removes the source only when they match.</summary>
    public bool VerifyAfterCopy
    {
        get => _checkBoxVerify.IsChecked;
        set => _checkBoxVerify.IsChecked = value;
    }

    /// <summary>Remembers the box for the next time the dialog opens. Called as the transfer starts.</summary>
    internal void RememberVerifyChoice() =>
        _settingsService?.Set(iTerminal.Domain.Data.Settings.TransferVerifyAfterCopy, _checkBoxVerify.IsChecked.ToString());

    /// <summary>Unticked: each existing target is asked about. Ticked: every one is overwritten.</summary>
    public FileConflictMode ConflictMode => _checkBoxOverwrite.IsChecked ? FileConflictMode.OverwriteAll : FileConflictMode.Ask;
    private Label _labelSource { get; set; }
    private Label _labelTarget { get; set; }
    protected override void ClearError() => ErrorMessage.Text = string.Empty;

    public ErrorMessage ErrorMessage { get; private set; }
    private Button _primaryButton { get; set; }
    private Button _cancelButton { get; set; }
    public Url BaseUrl { get; internal set; } = null!;

    protected TransferDialog(
        string name,
        string operationName,
        Command transferCommand,
        char primaryHotKeyChar,
        IContentModelService contentModelService,
        IBeepService beepService,
        IDateTimeProviderService dateTimeProviderService,
        IThemeService themeService,
        ISettingsService? settingsService = null,
        IDirectoryLister? directoryLister = null)
        : base(name, themeService)
    {
        _settingsService = settingsService;
        _contentModelService = contentModelService;
        _operationName = operationName;
        Title = OperationText(operationName);

        AddCommand(transferCommand);

        _labelSource = new Label(iConsole.Localization.UiText.Get("Label.Source", "Source") + ": ", themeService);
        TextBoxTarget = new FolderOrNewFileTextBox(beepService, dateTimeProviderService, themeService)
        {
            // The box holds a destination path, not a name; "Name" was a leftover from the create
            // dialogs and read as "rename to".
            Label = iConsole.Localization.UiText.Get("Label.To", "To"),
            Text = TargetUrl,
            MaxLength = Url.MaxLength,
            IsReadOnly = false
        };
        TextBoxTarget.WithDirectoryCompletion(directoryLister);
        TextBoxTarget.PropertyChanged += (_, _) => UpdateTargetPreview();
        var validator = (TextBoxTarget.ValidationModel as FolderOrNewFilesValidationModel);
        ErrorMessage = new ErrorMessage(validator!, themeService);

        _labelTarget = new Label(iConsole.Localization.UiText.Get("Label.Target", "Target") + ": ", themeService);
        _checkBoxOverwrite = new CheckBox(themeService)
        {
            Label = iConsole.Localization.UiText.Get("Label.Overwrite", "Overwrite"),
            IsChecked = false,
            IsEnabled = true,
            HotKeyChar = iConsole.Localization.HotKeys.VisibleIn(iConsole.Localization.UiText.Get("Label.Target", "Target"), 'O')
        };
        _checkBoxVerify = new CheckBox(themeService)
        {
            Label = iConsole.Localization.UiText.Get("Label.VerifyAfterCopy", "Verify after copy"),
            IsChecked = false,
            IsEnabled = true,
            HotKeyChar = iConsole.Localization.HotKeys.VisibleIn(iConsole.Localization.UiText.Get("Label.VerifyAfterCopy", "Verify after copy"), 'V')
        };
        _primaryButton = new Button(OperationText(operationName), transferCommand, themeService) { HotKeyChar = iConsole.Localization.HotKeys.VisibleIn(OperationText(operationName), primaryHotKeyChar) };
        _cancelButton = new CancelDialogButton(themeService);
        AddControl(_labelSource);
        AddControl(TextBoxTarget);
        AddControl(_labelTarget);
        AddControl(_checkBoxOverwrite);
        AddControl(_checkBoxVerify);
        AddControl(ErrorMessage);
        AddControl(_primaryButton);
        AddControl(_cancelButton);
    }

    /// <summary>The operation's name as a person reads it: the dialogs are told "Copy" or "Move".</summary>
    private static string OperationText(string operationName) => operationName switch
    {
        "Copy" => UiText.Get("Transfer.OpCopy", "Copy"),
        "Move" => UiText.Get("Transfer.OpMove", "Move"),
        _ => operationName,
    };

    private static string ItemsTitle(string operationName, int count) => operationName switch
    {
        "Copy" => string.Format(UiText.Get("Transfer.TitleCopyItems", "Copy {0} items"), count),
        "Move" => string.Format(UiText.Get("Transfer.TitleMoveItems", "Move {0} items"), count),
        _ => $"{operationName} {count} items",
    };

    private static string KindTitle(string operationName, bool file) => (operationName, file) switch
    {
        ("Copy", true) => UiText.Get("Transfer.TitleCopyFile", "Copy file"),
        ("Copy", false) => UiText.Get("Transfer.TitleCopyFolder", "Copy folder"),
        ("Move", true) => UiText.Get("Transfer.TitleMoveFile", "Move file"),
        ("Move", false) => UiText.Get("Transfer.TitleMoveFolder", "Move folder"),
        _ => $"{operationName} {(file ? "file" : "folder")}",
    };

    public override async Task OnInitializeAsync()
    {
        BaseUrl = _contentModelService.Url;
        // Read now, not at construction: the dialog is created once and settings have no change notification.
        _checkBoxVerify.IsChecked = _settingsService?.GetAsBool(iTerminal.Domain.Data.Settings.TransferVerifyAfterCopy) ?? false;
        var sourceModel = SourceModel ?? _contentModelService.GetFocusedModel() ?? _contentModelService.GetLastContentModel();
        var sources = iTerminal.Presentation.Commands.FocusedEntry.ActionableUrls(sourceModel);
        var url = sources.Count > 0 ? sources[0] : _contentModelService.FocusedFileUrl;
        var targetFolder = _contentModelService.NonFocusedFolderUrl;
        ArgumentNullException.ThrowIfNull(url);
        SourceUrl = url;
        SourceUrls = sources.Count > 0 ? sources : [url];
        TargetUrl = IsMultiple ? new Url(targetFolder!) : new Url(targetFolder!).Combine(iTerminal.Presentation.Commands.FocusedEntry.NameOf(url));
        TextBoxTarget.Text = DisplayTextOf(TargetUrl);
        TextBoxTarget.ScrollableModel.Reset();
        TextBoxTarget.ScrollableModel.ScrollableSize = new Size(TextBoxTarget.Text.Length, 1);
        TextBoxTarget.ScrollableModel.ViewSize = TextBoxTarget.ViewSize;

        if (IsMultiple)
        {
            Title = ItemsTitle(_operationName, SourceUrls.Count);
        }
        else if (SourceUrl.PathType == PathType.File)
        {
            Title = KindTitle(_operationName, file: true);
        }
        else
        {
            Title = KindTitle(_operationName, file: false);
        }

        await base.OnInitializeAsync();
    }

    /// <summary>Rows: border, blank, source, target box, resolved target, overwrite, verify, error, blank, buttons, border.</summary>
    internal const int DialogHeight = 11;

    public override void OnInitializeLayout()
    {
        // Sized first: the rows below are laid out from FieldWidth, which is read from ViewSize, and
        // the base pass lays the children out from what is assigned here. It used to run the other
        // way round, so the first layout of a freshly opened dialog used the previous size.
        if (Parent != null)
        {
            CenterInParent(new Size(80, DialogHeight));
        }

        _labelSource.Text = iConsole.Localization.UiText.Get("Label.Source", "Source") + ": " + (IsMultiple
            ? DescribeSources(SourceUrls).Shrink((int)FieldWidth - 8)
            : SourceUrl.Shrink((int)FieldWidth - 8));
        // One column for every row — the box's caption, the two path lines, the check boxes and the
        // error — as in the rename and delete dialogs; they used to start two columns apart.
        _labelSource.Position = new Position(FieldX, 2);
        _labelSource.ViewSize = new Size(FieldWidth, 1);
        TextBoxTarget.Position = new Position(FieldX, 3);
        TextBoxTarget.ViewSize = new Size(FieldWidth, 1);
        _labelTarget.Position = new Position(FieldX, 4);
        _labelTarget.ViewSize = new Size(FieldWidth, 1);
        _checkBoxOverwrite.Position = new Position(FieldX, 5);
        _checkBoxOverwrite.ViewSize = new Size(FieldWidth, 1);
        _checkBoxVerify.Position = new Position(FieldX, 6);
        _checkBoxVerify.ViewSize = new Size(FieldWidth, 1);
        ErrorMessage.Position = new Position(FieldX, 7);
        ErrorMessage.ViewSize = new Size(FieldWidth, 1);
        LayoutButtonRow(_primaryButton, _cancelButton);

        base.OnInitializeLayout();

        UpdateTargetPreview();
    }

    /// <summary>
    /// The resolved destination under the box. A bare name typed into the box is resolved against
    /// the source's folder, which is not what the box shows — so the line spells out where the copy
    /// will actually land. It used to be computed once when the dialog opened, and then showed the
    /// original target however the box was edited.
    /// </summary>
    private void UpdateTargetPreview()
    {
        if (_labelTarget is null || TextBoxTarget is null)
        {
            return;
        }

        string target;
        try
        {
            target = TargetUrl is null ? string.Empty : DisplayTextOf(TargetUrl);
        }
        catch
        {
            target = TextBoxTarget.Text ?? string.Empty;
        }

        string text = iConsole.Localization.UiText.Get("Label.Target", "Target") + ": " + target.Shrink((int)FieldWidth - 8);
        if (_labelTarget.Text != text)
        {
            _labelTarget.Text = text;
            StateHasChanged();
        }
    }

    internal string TargetPreviewForTest => _labelTarget.Text;

    /// <summary>
    /// A destination as the user reads it. A local one is shown as its path, as the source above it is; the file:// prefix
    /// stays for remote and archive destinations, whose path alone does not say where they are.
    /// </summary>
    internal static string DisplayTextOf(Url url) =>
        url.UrlScheme == "file://" ? url.Path : url.FullUrl;

    internal string SourceLabelForTest => _labelSource.Text;

    /// <summary>"3 files, 2 folders: a.txt, b.txt, …" — what the source line says for a multiple selection.</summary>
    internal static string DescribeSources(IReadOnlyList<Url> sources)
    {
        var folders = sources.Count(u => u.PathType == PathType.Folder);
        var files = sources.Count - folders;
        var parts = new List<string>();
        if (files > 0)
        {
            parts.Add(files == 1 ? UiText.Get("Transfer.OneFile", "1 file") : string.Format(UiText.Get("Transfer.Files", "{0} files"), files));
        }
        if (folders > 0)
        {
            parts.Add(folders == 1 ? UiText.Get("Transfer.OneFolder", "1 folder") : string.Format(UiText.Get("Transfer.Folders", "{0} folders"), folders));
        }

        return string.Join(", ", parts) + ": " + string.Join(", ", sources.Select(u => iTerminal.Presentation.Commands.FocusedEntry.NameOf(u)));
    }

    /// <summary>
    /// Where <paramref name="source"/> lands when several entries go into the folder in the box: that
    /// folder, under the source's own name. Built from the text rather than with
    /// <see cref="Url.Combine"/>, which only combines onto a URL already known to be a folder — and
    /// the folder typed may not exist yet (the operation creates it).
    /// </summary>
    public Url TargetUrlFor(Url source)
    {
        var name = iTerminal.Presentation.Commands.FocusedEntry.NameOf(source);
        return new Url(iTerminal.Application.Helper.UrlPath.Child(TargetUrl.FullUrl, name, source.PathType == PathType.Folder));
    }

    public void Reset()
    {
        BaseUrl = string.Empty;
        SourceUrl = string.Empty;
        SourceUrls = [];
        SourceModel = null;
        TargetUrl = string.Empty;
        ErrorMessage.Text = string.Empty;
    }
}
