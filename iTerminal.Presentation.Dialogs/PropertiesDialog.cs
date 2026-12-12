using iConsole.Localization;
using iConsole.Commands;
using iConsole.Controls;
using iConsole.Controls.Buttons;
using iConsole.Data;
using iConsole.Helper;
using iConsole.Interfaces;
using iTerminal.Security;
using iConsole.Services;
using iTerminal.Presentation.Controls;
using iTerminal.Application.Helper;
using iTerminal.Presentation.Helper;
using iTerminal.Application.Services.Labels;
using iTerminal.Presentation.Services.Labels;
using iTerminal.Application.Services.Origin;
using iTerminal.Application.Services.Properties;
using iTerminal.Application.Services.Security;
using System.Globalization;

namespace iTerminal.Presentation.Dialogs;

/// <summary>
/// Ctrl+F12: what the disk records about the file or folder under the cursor — where it is, how big,
/// its three dates, where it points when it is a link — and the part of that a user can change: the
/// read-only, hidden, system and archive attributes on Windows, the permission bits elsewhere, and the
/// dates (yyyy-MM-dd HH:mm:ss; the created date only on Windows, the others everywhere).
///
/// <para>A folder's size is everything under it, added up on a background task
/// (<see cref="MeasureTask"/>) while the dialog is already up and showing the running total;
/// closing the dialog stops the walk.</para>
/// </summary>
public class PropertiesDialog : FormDialog
{
    private static readonly string[] CaptionNames = ["Name", "Location", "Type", "Points to", "Size", "Contains", "Created", "Modified", "Accessed", "Permissions", "Colour", "Tags"];
    private const int InfoRows = 18;
    // Two is all a 15-row terminal leaves with three date boxes: at four the buttons overlapped and drew "])]" over each other.
    private const int MinInfoRows = 2;
    private static readonly string[] DateFormats = ["yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH:mm"];

    private readonly IFilePropertiesService _propertiesService;
    private readonly IContentModelService _contentModelService;
    private readonly IFileLabelService? _labels;
    private readonly IFileOriginService? _originService;
    private readonly InfoLines _info;
    private readonly CheckBox _checkBoxReadOnly;
    private readonly CheckBox _checkBoxHidden;
    private readonly CheckBox _checkBoxSystem;
    private readonly CheckBox _checkBoxArchive;
    private readonly TextBox _textBoxMode;
    private readonly TextBox _textBoxCreated;
    private readonly TextBox _textBoxModified;
    private readonly TextBox _textBoxAccessed;
    private readonly Label _errorLabel;
    private readonly Button _applyButton;
    private readonly Button _cancelButton;
    private readonly Button? _permissionsButton;
    private readonly Button? _removeMarkButton;
    private readonly AccessControlDialog? _accessControlDialog;
    private readonly bool _usesAttributes = OperatingSystem.IsWindows();

    /// <summary>The date fields this system shows: the created date only on Windows, where it can be set.</summary>
    private TextBox[] DateBoxes => _usesAttributes
        ? [_textBoxCreated, _textBoxModified, _textBoxAccessed]
        : [_textBoxModified, _textBoxAccessed];
    private CancellationTokenSource? _cancellation;
    private FolderMeasure? _measure;
    private bool _measureComplete;

    public PropertiesDialog(
        IFilePropertiesService propertiesService,
        IContentModelService contentModelService,
        IBeepService beepService,
        IDateTimeProviderService dateTimeProviderService,
        IThemeService themeService,
        IFileLabelService? labels = null,
        AccessControlDialog? accessControlDialog = null,
        IFileOriginService? originService = null)
        : base(nameof(PropertiesDialog), themeService)
    {
        _propertiesService = propertiesService;
        _contentModelService = contentModelService;
        _labels = labels;
        _accessControlDialog = accessControlDialog;
        _originService = originService;
        Title = iConsole.Localization.UiText.Get("Menu.Properties", "Properties");
        var applyCommand = new ApplyCommand();
        AddCommand(applyCommand);
        if (accessControlDialog is not null)
        {
            var permissionsCommand = new PermissionsCommand();
            AddCommand(permissionsCommand);
            _permissionsButton = new Button(UiText.Get("Button.Permissions", "Permissions… (^P)"), permissionsCommand, themeService);
        }

        if (originService is not null)
        {
            var removeMarkCommand = new RemoveMarkCommand();
            AddCommand(removeMarkCommand);
            _removeMarkButton = new Button(UiText.Get("Button.RemoveMark", "Remove mark (^F)"), removeMarkCommand, themeService);
        }

        _info = new InfoLines(themeService);
        _checkBoxReadOnly = new CheckBox(themeService) { Label = UiText.Get("Field.ReadOnly", "Read-only") };
        _checkBoxHidden = new CheckBox(themeService) { Label = UiText.Get("Field.Hidden", "Hidden") };
        _checkBoxSystem = new CheckBox(themeService) { Label = UiText.Get("Field.System", "System") };
        _checkBoxArchive = new CheckBox(themeService) { Label = UiText.Get("Field.Archive", "Archive") };
        _textBoxMode = new TextBox(beepService, dateTimeProviderService, themeService) { Label = UiText.Get("Field.ModeOctal", "Mode (octal)") };
        // The three date boxes are labelled to the same width, so their fields start in one column instead of three.
        string createdLabel = UiText.Get("Field.Created", "Created"), modifiedLabel = UiText.Get("Field.Modified", "Modified"), accessedLabel = UiText.Get("Field.Accessed", "Accessed");
        int dateLabelWidth = Math.Max(createdLabel.Length, Math.Max(modifiedLabel.Length, accessedLabel.Length));
        _textBoxCreated = new TextBox(beepService, dateTimeProviderService, themeService) { Label = createdLabel.PadLeft(dateLabelWidth) };
        _textBoxModified = new TextBox(beepService, dateTimeProviderService, themeService) { Label = modifiedLabel.PadLeft(dateLabelWidth) };
        _textBoxAccessed = new TextBox(beepService, dateTimeProviderService, themeService) { Label = accessedLabel.PadLeft(dateLabelWidth) };
        _errorLabel = new Label(string.Empty, themeService);
        _applyButton = new Button(iConsole.Localization.UiText.Get("Common.Apply", "Apply"), applyCommand, themeService);
        _cancelButton = new CancelDialogButton(themeService);

        // Only the controls this system has a use for are attached at all. Attached and hidden,
        // they would be shown again by ShowAsync, which shows every child.
        if (_usesAttributes)
        {
            AddControl(_checkBoxReadOnly);
            AddControl(_checkBoxHidden);
            AddControl(_checkBoxSystem);
            AddControl(_checkBoxArchive);
        }
        else
        {
            AddControl(_textBoxMode);
        }

        AddControl(_textBoxModified);
        AddControl(_textBoxAccessed);
        if (_usesAttributes)
        {
            AddControl(_textBoxCreated);
        }

        AddControl(_info);
        AddControl(_errorLabel);
        if (_permissionsButton is not null)
        {
            AddControl(_permissionsButton);
        }

        if (_removeMarkButton is not null)
        {
            AddControl(_removeMarkButton);
        }

        AddControl(_applyButton);
        AddControl(_cancelButton);
    }

    private CancellationTokenSource? _originCancellation;
    private int _originGeneration;
    private volatile FileOrigin? _origin;
    private volatile bool _removeArmed;
    private volatile string? _removeError;

    /// <summary>The mark of the file shown, once read on its background task; null when it has none.</summary>
    public FileOrigin? Origin => _origin;

    /// <summary>The read of the mark (and the re-read after a removal); nothing waits on it, it exists so a test can.</summary>
    public Task OriginTask { get; private set; } = Task.CompletedTask;

    /// <summary>True between asking to remove the mark and the answer.</summary>
    public bool IsRemoveArmed => _removeArmed;

    /// <summary>A file, not a folder and not a link: the entry the mark can be read of.</summary>
    private bool CanHaveOrigin => _originService is not null && Properties is { IsFolder: false, LinkTarget: null };

    private void StartReadingOrigin()
    {
        _originCancellation?.Cancel();
        _originCancellation?.Dispose();
        int generation = Interlocked.Increment(ref _originGeneration);
        _origin = null;
        if (!CanHaveOrigin || Properties is not { } properties)
        {
            OriginTask = Task.CompletedTask;
            return;
        }

        CancellationTokenSource cancellation = _originCancellation = new CancellationTokenSource();
        CancellationToken token = cancellation.Token;
        OriginTask = Task.Run(async () =>
        {
            try
            {
                FileOrigin? origin = await _originService!.ReadAsync(properties.Path, token);
                if (generation == Volatile.Read(ref _originGeneration) && !token.IsCancellationRequested)
                {
                    _origin = origin;
                }
            }
            catch (OperationCanceledException)
            {
                // Intentionally empty: there is nothing to do for this case.
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // A file whose mark cannot be read shows none.
            }
        }, CancellationToken.None);
    }

    /// <summary>Ctrl+F, or the button: asks whether to remove the mark. Nothing is asked of a file that has none.</summary>
    public void ArmRemoveMark()
    {
        if (_origin is null || !CanHaveOrigin)
        {
            return;
        }

        _removeError = null;
        _removeArmed = true;
        UpdateLines();
    }

    /// <summary>The answer to the question: y removes on a task and reads the mark again; anything else withdraws.</summary>
    private void AnswerRemoveMark(bool yes)
    {
        _removeArmed = false;
        if (yes && Properties is { } properties && _originService is not null)
        {
            _originCancellation?.Cancel();
            _originCancellation?.Dispose();
            int generation = Interlocked.Increment(ref _originGeneration);
            CancellationTokenSource cancellation = _originCancellation = new CancellationTokenSource();
            CancellationToken token = cancellation.Token;
            OriginTask = Task.Run(async () =>
            {
                try
                {
                    bool removed = await _originService.RemoveAsync(properties.Path, token);
                    FileOrigin? origin = await _originService.ReadAsync(properties.Path, token);
                    if (generation == Volatile.Read(ref _originGeneration) && !token.IsCancellationRequested)
                    {
                        _origin = origin;
                        _removeError = removed ? null : UiText.Get("Msg.RemoveMarkFailed", "Error: the mark could not be removed.");
                    }
                }
                catch (OperationCanceledException)
                {
                    // Intentionally empty: there is nothing to do for this case.
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    _removeError = string.Format(UiText.Get("Msg.ErrorPrefix", "Error: {0}"), exception.Message);
                }
            }, CancellationToken.None);
        }

        UpdateLines();
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        if (_removeArmed)
        {
            yield return ("y", UiText.Get("DialogHint.RemoveMarkYes", "Remove the mark"));
            yield return ("n / Esc", UiText.Get("DialogHint.RemoveMarkNo", "Keep the mark"));
            yield break;
        }

        if (_originService is not null)
        {
            yield return ("Ctrl+F", UiText.Get("DialogHint.RemoveMark", "Remove the download mark (asks y/n)"));
        }
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (_removeArmed)
        {
            // The question is answered ahead of the text boxes, so a y or n is never typed into a date.
            bool plain = !keyEvent.Alt && !keyEvent.Control;
            AnswerRemoveMark(keyEvent.ConsoleKey == ConsoleKey.Y && plain);
            return true;
        }

        return await base.HandleKeyEventAsync(keyEvent);
    }

    /// <summary>Opens the access control list of the entry shown, over this dialog.</summary>
    public async Task ShowPermissionsAsync()
    {
        if (_accessControlDialog is null || Properties is not { } properties)
        {
            return;
        }

        _accessControlDialog.Load(properties.Path);
        await ShowDialogAsync(_accessControlDialog);
    }

    /// <summary>What was read when the dialog opened; null when the entry could not be read.</summary>
    public FileProperties? Properties { get; private set; }

    /// <summary>The folder's contents so far, or in full once <see cref="MeasureTask"/> is done.</summary>
    public FolderMeasure? Measure => _measure;

    /// <summary>The walk adding up a folder; nothing waits on it, it exists so a test can.</summary>
    public Task MeasureTask { get; private set; } = Task.CompletedTask;

    public string Details => _info.Text;

    public string Error => _errorLabel.Text;

    protected override void ClearError() => _errorLabel.Text = string.Empty;

    public bool IsReadOnlyChecked { get => _checkBoxReadOnly.IsChecked; set => _checkBoxReadOnly.IsChecked = value; }
    public bool IsHiddenChecked { get => _checkBoxHidden.IsChecked; set => _checkBoxHidden.IsChecked = value; }
    public bool IsSystemChecked { get => _checkBoxSystem.IsChecked; set => _checkBoxSystem.IsChecked = value; }
    public bool IsArchiveChecked { get => _checkBoxArchive.IsChecked; set => _checkBoxArchive.IsChecked = value; }

    public string Mode
    {
        get => _textBoxMode.Text ?? string.Empty;
        set => _textBoxMode.Text = value ?? string.Empty;
    }

    public string CreatedText { get => _textBoxCreated.Text ?? string.Empty; set => _textBoxCreated.Text = value ?? string.Empty; }

    public string ModifiedText { get => _textBoxModified.Text ?? string.Empty; set => _textBoxModified.Text = value ?? string.Empty; }

    public string AccessedText { get => _textBoxAccessed.Text ?? string.Empty; set => _textBoxAccessed.Text = value ?? string.Empty; }


    /// <summary>Sets the local file or folder; call before showing the dialog.</summary>
    public void Load(string path)
    {
        _measure = null;
        _measureComplete = false;
        _errorLabel.Text = string.Empty;
        _removeArmed = false;
        _removeError = null;
        _origin = null;

        try
        {
            // One stat: quick enough for the key handler, and the dialog opens already filled in.
            Properties = _propertiesService.Read(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            Properties = null;
            _errorLabel.Text = string.Format(UiText.Get("Msg.ErrorPrefix", "Error: {0}"), exception.Message);
            return;
        }

        var attributes = Properties.Attributes;
        _checkBoxReadOnly.IsChecked = (attributes & FileAttributes.ReadOnly) != 0;
        _checkBoxHidden.IsChecked = (attributes & FileAttributes.Hidden) != 0;
        _checkBoxSystem.IsChecked = (attributes & FileAttributes.System) != 0;
        _checkBoxArchive.IsChecked = (attributes & FileAttributes.Archive) != 0;
        Mode = Properties.UnixMode is { } mode ? FilePropertiesService.ToOctal(mode) : string.Empty;
        CreatedText = Date(Properties.Created);
        ModifiedText = Date(Properties.Modified);
        AccessedText = Date(Properties.Accessed);
    }

    public override async Task OnInitializeAsync()
    {
        Title = Properties is { } properties ? string.Format(UiText.Get("Dialog.PropertiesOf", "Properties of {0}"), properties.Name) : UiText.Get("Menu.Properties", "Properties");
        _textBoxMode.ScrollableModel.Reset();
        _textBoxMode.ScrollableModel.ScrollableSize = new Size(Mode.Length, 1);
        _textBoxMode.ScrollableModel.CursorPosition.X = Mode.Length;
        foreach (var box in DateBoxes)
        {
            box.ScrollableModel.Reset();
            box.ScrollableModel.ScrollableSize = new Size(box.Text?.Length ?? 0, 1);
            box.ScrollableModel.CursorPosition.X = box.Text?.Length ?? 0;
        }

        await base.OnInitializeAsync();
        StartMeasuring();
        StartReadingOrigin();
        UpdateLines();
    }

    private void StartMeasuring()
    {
        _cancellation?.Cancel();
        _cancellation?.Dispose();
        var cancellation = _cancellation = new CancellationTokenSource();
        CancellationToken token = cancellation.Token;

        // A linked folder is not measured: what is behind it is another folder's.
        if (Properties is not { IsFolder: true, LinkTarget: null } properties)
        {
            return;
        }

        MeasureTask = Task.Run(async () =>
        {
            try
            {
                var progress = new InlineProgress(measure => _measure = measure);
                var measure = await _propertiesService.MeasureAsync(properties.Path, progress, token);
                if (!token.IsCancellationRequested)
                {
                    _measure = measure;
                    _measureComplete = true;
                }
            }
            catch (OperationCanceledException)
            {
                // Intentionally empty: there is nothing to do for this case.
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                _measureComplete = true;
            }
        }, CancellationToken.None);
    }

    /// <summary><see cref="Progress{T}"/> posts to a synchronization context; this reports where it is called.</summary>
    private sealed class InlineProgress(Action<FolderMeasure> report) : IProgress<FolderMeasure>
    {
        public void Report(FolderMeasure value) => report(value);
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();

        // The info block is as tall as the screen leaves room for. At a fixed 18 rows the dialog was 30 rows tall:
        // on a 24-row terminal it was cut down to the screen and the last date box landed on the bottom border.
        int infoRows = Parent is { ViewSize.Height: > 0 } host
            ? Math.Clamp((int)host.ViewSize.Height - 9 - DateBoxes.Length, MinInfoRows, InfoRows)
            : InfoRows;

        if (Parent != null)
        {
            CenterInParent(new Size(Math.Clamp((int)Parent.ViewSize.Width - 8, 50, 86), infoRows + 9 + DateBoxes.Length));
        }

        _info.Position = new Position(FieldX, 1);
        _info.ViewSize = new Size(FieldWidth, infoRows);

        var row = infoRows + 2;
        if (_usesAttributes)
        {
            // Two to a row.
            var half = Math.Max(1, FieldWidth / 2);
            _checkBoxReadOnly.Position = new Position(FieldX, row);
            _checkBoxHidden.Position = new Position(FieldX + half, row);
            _checkBoxSystem.Position = new Position(FieldX, row + 1);
            _checkBoxArchive.Position = new Position(FieldX + half, row + 1);
            foreach (var checkBox in new[] { _checkBoxReadOnly, _checkBoxHidden, _checkBoxSystem, _checkBoxArchive })
            {
                checkBox.ViewSize = new Size(half, 1);
            }
        }
        else
        {
            _textBoxMode.Position = new Position(FieldX, row);
            _textBoxMode.ViewSize = new Size(FieldWidth, 1);
            _textBoxMode.ScrollableModel.ViewSize = _textBoxMode.ViewSize;
        }

        // The dates sit under the attributes or the mode, with the error line under them.
        var dateRow = row + 3;
        foreach (var (box, index) in DateBoxes.Select((box, index) => (box, index)))
        {
            box.Position = new Position(FieldX, dateRow + index);
            box.ViewSize = new Size(FieldWidth, 1);
            box.ScrollableModel.ViewSize = box.ViewSize;
        }

        _errorLabel.Position = new Position(FieldX, dateRow + DateBoxes.Length);
        _errorLabel.ViewSize = new Size(FieldWidth, 1);
        if (_permissionsButton is not null)
        {
            // The row under the error line, which the two-button row below has no room beside.
            _permissionsButton.Position = new Position(FieldX, dateRow + DateBoxes.Length + 1);
            _permissionsButton.ViewSize = new Size(Math.Min(Math.Max(PrimaryButtonWidth + 2, _permissionsButton.Title.Length + 2), FieldWidth), 1);
        }

        if (_removeMarkButton is not null)
        {
            // Beside Permissions when there is one, else on the row it would have taken.
            // Wide enough for the caption in the chosen language ("Markierung entfernen (^F)").
            long x = _permissionsButton is not null ? FieldX + _permissionsButton.ViewSize.Width + 2 : FieldX;
            _removeMarkButton.Position = new Position(x, dateRow + DateBoxes.Length + 1);
            // Never past the field's right edge: on a narrow dialog the button ran over the border.
            _removeMarkButton.ViewSize = new Size(Math.Max(1, Math.Min(Math.Max(PrimaryButtonWidth + 4, _removeMarkButton.Title.Length + 2), FieldX + FieldWidth - x)), 1);
        }

        LayoutButtonRow(_applyButton, _cancelButton);
    }

    /// <summary>The folder's total lands on a worker: the idle pass brings the lines in step with it.</summary>
    public override void OnIdle()
    {
        base.OnIdle();
        UpdateLines();
    }

    /// <summary>A caption in the chosen language; one that is not in the list (the warning's) is already translated.</summary>
    private static string Caption(string english) =>
        english.Length > 0 && Array.IndexOf(CaptionNames, english) >= 0 ? UiText.Get("Properties.Cap." + english.Replace(" ", string.Empty), english) : english;

    /// <summary>One more than the longest caption, so a value never touches it, whatever the language.</summary>
    private static int CaptionWidth => Math.Max(CaptionNames.Max(name => Caption(name).Length), UiText.Get("Disguise.Caption", "Warning").Length) + 1;

    private static string Row(string caption, string value) => Caption(caption).PadRight(CaptionWidth) + value;

    /// <summary>"3 files" in the chosen language, with its own singular and plural.</summary>
    private static string Counted(long count, string noun)
    {
        var key = $"Properties.{noun}.{(count == 1 ? "One" : "Many")}";
        var singular = noun == "Files" ? "{0} file" : "{0} folder";
        var plural = noun == "Files" ? "{0} files" : "{0} folders";
        return string.Format(UiText.Get(key, count == 1 ? singular : plural), count.ToString("N0", CultureInfo.InvariantCulture));
    }

    private static string Date(DateTime time) => time.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    private void UpdateLines()
    {
        if (Properties is not { } properties)
        {
            _info.Lines = [];
            return;
        }

        var valueWidth = Math.Max(10, (int)_info.ViewSize.Width - CaptionWidth);
        var isLink = properties.LinkTarget is not null;
        string kind;
        if (isLink) kind = properties.IsFolder ? UiText.Get("Properties.Kind.LinkFolder", "Link to a folder") : UiText.Get("Properties.Kind.LinkFile", "Link to a file");
        else kind = properties.IsFolder ? UiText.Get("Properties.Kind.Folder", "Folder") : UiText.Get("Properties.Kind.File", "File");
        var lines = new List<InfoLines.Line>
        {
            new(Row("Name", FileDisguise.Mask(properties.Name).Shrink(valueWidth) ?? string.Empty)),
            new(Row("Location", (Path.GetDirectoryName(properties.Path) ?? string.Empty).Shrink(valueWidth) ?? string.Empty)),
            new(Row("Type", kind)),
        };

        if (!properties.IsFolder && !isLink)
        {
            // Name checks, plus the first bytes when the info strip has already read them (the cache; no I/O here).
            DisguiseFindings findings = FileDisguiseCache.Findings(properties.Path, properties.Name);
            FileDisguiseCache.TryGet(properties.Path, out FileKind detected);
            foreach (string sentence in FileDisguiseMessage.Describe(properties.Name, findings, detected))
            {
                lines.Add(new(Row(UiText.Get("Disguise.Caption", "Warning"), sentence.Shrink(valueWidth) ?? string.Empty), ThemeService.CurrentColorScheme.Error));
            }

            if (findings.HasFlag(DisguiseFindings.HiddenCharacters))
            {
                lines.Add(new(Row(string.Empty, FileDisguise.Reveal(properties.Name).Shrink(valueWidth) ?? string.Empty), ThemeService.CurrentColorScheme.Error));
            }
        }

        if (isLink)
        {
            lines.Add(new(Row("Points to", properties.LinkTarget.Shrink(valueWidth) ?? string.Empty)));
        }

        if (properties.Size is { } size)
        {
            lines.Add(new(Row("Size", FilePropertiesService.FormatSize(size))));
        }
        else if (!isLink)
        {
            var measure = _measure ?? FolderMeasure.Empty;
            var contains = $"{Counted(measure.Files, "Files")}, {Counted(measure.Folders, "Folders")}";
            lines.Add(new(Row("Size", FilePropertiesService.FormatSize(measure.Bytes) + (_measureComplete ? string.Empty : " …"))));
            lines.Add(new(Row("Contains", _measureComplete ? contains : string.Format(UiText.Get("Properties.SoFar", "{0} so far"), contains))));
            if (measure.Unreadable > 0)
            {
                // A total that left folders out is a lower bound, and has to say so.
                lines.Add(new(Row(string.Empty, string.Format(UiText.Get("Properties.Unreadable", "at least — {0} could not be read"), Counted(measure.Unreadable, "Folders"))), ThemeService.CurrentColorScheme.Error));
            }
        }

        lines.Add(new(Row("Created", Date(properties.Created))));
        lines.Add(new(Row("Modified", Date(properties.Modified))));
        lines.Add(new(Row("Accessed", Date(properties.Accessed))));
        if (properties.UnixMode is { } mode)
        {
            lines.Add(new(Row("Permissions", FilePropertiesService.ToSymbolic(mode))));
        }

        if (_labels is not null)
        {
            // The colour and the tags the file was given in the labels dialog; "none" where it has none.
            var label = _labels.Get(properties.Path);
            lines.Add(new(Row("Colour", label.Colour == LabelColour.None ? UiText.Get("Properties.NoColour", "none") : LabelColours.Name(label.Colour))));
            lines.Add(new(Row("Tags", label.Tags.Count == 0 ? UiText.Get("Properties.NoTags", "none") : (FileLabelTags.Format(label.Tags)).Shrink(valueWidth) ?? string.Empty)));
        }

        if (CanHaveOrigin)
        {
            AddOriginLines(lines, valueWidth);
        }

        _info.Lines = lines;
    }

    private void AddOriginLines(List<InfoLines.Line> lines, int valueWidth)
    {
        if (_origin is { } origin)
        {
            string marked;
            if (origin.ZoneId is { } zone) marked = $"{origin.ZoneName} (zone {zone})";
            else marked = origin.Quarantine is not null ? UiText.Get("Field.OriginQuarantined", "Quarantined") : UiText.Get("Field.OriginDownloaded", "Downloaded");
            lines.Add(new(Row(UiText.Get("Field.OriginMarked", "Marked"), marked.Shrink(valueWidth) ?? string.Empty), origin.ZoneId is < 3 ? null : ThemeService.CurrentColorScheme.Error));
            if (origin.Source is { } source)
            {
                lines.Add(new(Row(UiText.Get("Field.OriginFrom", "From"), source.Shrink(valueWidth) ?? string.Empty)));
            }

            if (origin.ReferrerUrl is { } referrer)
            {
                lines.Add(new(Row(UiText.Get("Field.OriginReferrer", "Referrer"), referrer.Shrink(valueWidth) ?? string.Empty)));
            }
        }

        if (_removeArmed)
        {
            lines.Add(new(UiText.Get("Msg.RemoveMarkAsk", "Remove the mark so the file is no longer flagged as downloaded? y/n"), ThemeService.CurrentColorScheme.Error));
        }
        else if (_removeError is { } error)
        {
            lines.Add(new(error.Shrink(valueWidth + CaptionWidth) ?? string.Empty, ThemeService.CurrentColorScheme.Error));
        }
    }

    /// <summary>
    /// Writes the attributes, the mode and the dates that differ from what was read, and closes. False,
    /// with <see cref="Error"/> saying why, when a date or the mode is not one or the disk refuses. Nothing is written when a
    /// date does not parse.
    /// </summary>
    public bool Apply()
    {
        if (Properties is not { } properties)
        {
            Close();
            return true;
        }

        if (!TryChangedDate(CreatedText, properties.Created, out var created)
            || !TryChangedDate(ModifiedText, properties.Modified, out var modified)
            || !TryChangedDate(AccessedText, properties.Accessed, out var accessed))
        {
            _errorLabel.Text = UiText.Get("Msg.ErrorDate", "Error: a date is yyyy-MM-dd HH:mm:ss, such as 2024-05-01 10:20:30.");
            return false;
        }

        try
        {
            if (_usesAttributes)
            {
                var wanted = (IsReadOnlyChecked ? FileAttributes.ReadOnly : 0)
                    | (IsHiddenChecked ? FileAttributes.Hidden : 0)
                    | (IsSystemChecked ? FileAttributes.System : 0)
                    | (IsArchiveChecked ? FileAttributes.Archive : 0);
                if (wanted != (properties.Attributes & FilePropertiesService.ChangeableAttributes))
                {
                    _propertiesService.Apply(properties.Path, wanted, unixMode: null);
                }
            }
            else
            {
                if (FilePropertiesService.ParseOctal(Mode) is not { } mode)
                {
                    _errorLabel.Text = UiText.Get("Msg.ErrorMode", "Error: the mode is three or four octal digits, such as 644 or 755.");
                    return false;
                }

                if (mode != properties.UnixMode)
                {
                    _propertiesService.Apply(properties.Path, attributes: null, mode);
                }
            }

            if (created is not null || modified is not null || accessed is not null)
            {
                _propertiesService.SetTimes(properties.Path, created, modified, accessed);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            _errorLabel.Text = string.Format(UiText.Get("Msg.ErrorPrefix", "Error: {0}"), exception.Message);
            return false;
        }

        Close();
        RefreshPanels();
        return true;
    }

    /// <summary>
    /// The date the text names when it differs from the one the entry has; null when it is the same. False when the text is
    /// not a date. The disk keeps finer than the text shows, so the comparison is to the second.
    /// </summary>
    private static bool TryChangedDate(string text, DateTime current, out DateTime? changed)
    {
        changed = null;
        if (!DateTime.TryParseExact(text.Trim(), DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
        {
            return false;
        }

        if (Date(time) != Date(current))
        {
            changed = time;
        }

        return true;
    }

    private void RefreshPanels() => PanelRefreshHelper.RefreshLocalPanels(_contentModelService);

    public override void Close()
    {
        if (!BeginClose()) return;
        // Nobody is left to read the total, and the walk can be of a whole disk.
        _cancellation?.Cancel();
        _originCancellation?.Cancel();
        _removeArmed = false;
        base.Close();
    }

    /// <summary>Ctrl+P, or the Permissions button: who may do what (<see cref="AccessControlDialog"/>).</summary>
    private sealed class PermissionsCommand : Command
    {
        public override string Title => UiText.Get("Command.Permissions", "Permissions");
        public override string Description => "Edit the access control list and the owner of this entry.";

        public override Key? Key { get; init; } =
            new Key(ConsoleKey.P, false, false, true);

        public override async Task ExecuteAsync(object? args)
        {
            var dialog = Control as PropertiesDialog ?? Control?.Parent as PropertiesDialog;
            if (dialog is not null)
            {
                await dialog.ShowPermissionsAsync();
            }
        }
    }

    /// <summary>Ctrl+F, or the Remove mark button: asks, then removes the download mark like Unblock-File.</summary>
    private sealed class RemoveMarkCommand : Command
    {
        public override string Title => UiText.Get("Command.RemoveMark", "Remove mark");
        public override string Description => "Remove the mark that says the file came from the internet.";

        public override Key? Key { get; init; } =
            new Key(ConsoleKey.F, false, false, true);

        public override Task ExecuteAsync(object? args)
        {
            var dialog = Control as PropertiesDialog ?? Control?.Parent as PropertiesDialog;
            dialog?.ArmRemoveMark();
            return Task.CompletedTask;
        }
    }

    /// <summary>Enter, or the Apply button.</summary>
    private sealed class ApplyCommand : Command
    {
        public override string Title => UiText.Get("Button.Apply", "Apply");
        public override string Description => "Write the changed attributes and close.";

        public override Key? Key { get; init; } =
            new Key(ConsoleKey.Enter, false, false, false);

        public override Task ExecuteAsync(object? args)
        {
            var dialog = Control as PropertiesDialog ?? Control?.Parent as PropertiesDialog;
            dialog?.Apply();
            return Task.CompletedTask;
        }
    }
}
