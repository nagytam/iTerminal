using Microsoft.Extensions.DependencyInjection;
using iConsole.Data;
using iConsole.Services;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// F5 and F6: where the row goes (the other panel's folder, or one typed over it) and whether an item there may be replaced. Enter hands
/// the choice to <c>accept</c>, which runs the copy or move off the key handler. Its layout is in <c>TransferDialog.xaml</c>.
/// </summary>
public sealed partial class TransferDialog : FormXamlDialog
{
    private readonly string _sourceFolder;
    private readonly Action<string, string?, bool> _accept;

    public TransferDialog(IThemeService themeService, IServiceProvider services, TransferModel model, string sourceFolder, Action<string, string?, bool> accept)
        : base(model.Title, themeService)
    {
        ViewModel = model;
        _sourceFolder = sourceFolder;
        _accept = accept;
        InitializeComponent(services, ViewModel);
    }

    public TransferModel ViewModel { get; }

    protected override bool IsForm => true;

    protected override iConsole.Controls.IControl? InitialFocus => TargetBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(80, Parent.ViewSize.Width), Math.Min(11, Parent.ViewSize.Height));

    public override bool Accept()
    {
        if (ViewModel.Validate(_sourceFolder) is not { } folder)
        {
            return false;
        }
        _accept(folder, ViewModel.NewName, ViewModel.Overwrite);
        return true;
    }
}

/// <summary>F7: the name of a new folder in the active panel. Its layout is in <c>NewFolderDialog.xaml</c>.</summary>
public sealed partial class NewFolderDialog : FormXamlDialog
{
    private readonly Action<string> _accept;

    public NewFolderDialog(IThemeService themeService, IServiceProvider services, NewFolderModel model, Action<string> accept)
        : base("Create folder", themeService)
    {
        ViewModel = model;
        _accept = accept;
        InitializeComponent(services, ViewModel);
    }

    public NewFolderModel ViewModel { get; }

    protected override bool IsForm => true;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(60, Parent.ViewSize.Width), Math.Min(7, Parent.ViewSize.Height));

    public override bool Accept()
    {
        if (ViewModel.Validate() is not { } name)
        {
            return false;
        }
        _accept(name);
        return true;
    }
}

/// <summary>
/// F8: what is deleted, to the recycle bin where there is one, and for a folder everything in it. Nothing is deleted until Enter; Esc
/// keeps it. Its layout is in <c>DeleteDialog.xaml</c>.
/// </summary>
public sealed partial class DeleteDialog : FormXamlDialog
{
    private readonly Action<bool> _accept;

    public DeleteDialog(IThemeService themeService, IServiceProvider services, DeleteModel model, Action<bool> accept)
        : base(model.Heading, themeService)
    {
        ViewModel = model;
        _accept = accept;
        InitializeComponent(services, ViewModel);
    }

    public DeleteModel ViewModel { get; }

    protected override bool IsForm => true;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(80, Parent.ViewSize.Width), Math.Min(8, Parent.ViewSize.Height));

    /// <summary>The end of a long path is what matters: the name of what is about to be deleted.</summary>
    public override async Task ShowAsync()
    {
        await base.ShowAsync();
        PathBox.Select(ViewModel.Url.Length, 0);
    }

    public override bool Accept()
    {
        if (!ViewModel.Validate())
        {
            return false;
        }
        _accept(ViewModel.MoveToRecycleBin);
        return true;
    }
}

/// <summary>Shift+F6: a new name for the active row, in its folder. Its layout is in <c>RenameDialog.xaml</c>.</summary>
public sealed partial class RenameDialog : FormXamlDialog
{
    private readonly Action<string, bool> _accept;

    public RenameDialog(IThemeService themeService, IServiceProvider services, RenameModel model, Action<string, bool> accept)
        : base("Rename", themeService)
    {
        ViewModel = model;
        _accept = accept;
        InitializeComponent(services, ViewModel);
    }

    public RenameModel ViewModel { get; }

    /// <summary>The name, without its extension, is selected once the dialog is up, so typing replaces it.</summary>
    public override async Task ShowAsync()
    {
        await base.ShowAsync();
        var (start, length) = ViewModel.InitialSelection;
        NameBox.Select(start, length);
    }

    protected override bool IsForm => true;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(80, Parent.ViewSize.Width), Math.Min(7, Parent.ViewSize.Height));

    public override bool Accept()
    {
        if (ViewModel.Validate() is not { } name)
        {
            return false;
        }
        _accept(name, ViewModel.Overwrite);
        return true;
    }
}

/// <summary>
/// Num+ and Num-: marks or unmarks the active panel's rows whose name matches a pattern. A pattern that takes no row keeps the dialog
/// open and says so, rather than closing as though it had worked. Its layout is in <c>MarkPatternDialog.xaml</c>.
/// </summary>
public sealed partial class MarkPatternDialog : FormXamlDialog
{
    private readonly Func<MarkPatternModel, int> _apply;

    public MarkPatternDialog(IThemeService themeService, IServiceProvider services, MarkPatternModel model, Func<MarkPatternModel, int> apply)
        : base(model.Marking ? iConsole.Localization.UiText.Get("Dialog.MarkFiles", "Mark files") : iConsole.Localization.UiText.Get("Dialog.UnmarkFiles", "Unmark files"), themeService)
    {
        ViewModel = model;
        _apply = apply;
        InitializeComponent(services, ViewModel);
        Buttons.Letter = model.Marking ? "M" : "U";
    }

    public MarkPatternModel ViewModel { get; }

    protected override bool IsForm => true;

    protected override iConsole.Controls.IControl? InitialFocus => PatternBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(60, Parent.ViewSize.Width), Math.Min(7, Parent.ViewSize.Height));

    public override bool Accept()
    {
        if (string.IsNullOrWhiteSpace(ViewModel.Pattern))
        {
            ViewModel.Error = iConsole.Localization.UiText.Get("Msg.TypePattern", "Type a pattern, such as *.jpg;*.png.");
            return false;
        }
        if (_apply(ViewModel) == 0)
        {
            ViewModel.Error = string.Format(ViewModel.Marking
                ? iConsole.Localization.UiText.Get("Msg.NoFileMatches", "No file matches {0}.")
                : iConsole.Localization.UiText.Get("Msg.NoMarkedFileMatches", "No marked file matches {0}."), ViewModel.Pattern.Trim());
            return false;
        }
        return true;
    }
}

/// <summary>Ctrl+L: where a link to the entry under the cursor goes, and what kind it is. Its layout is in <c>CreateLinkDialog.xaml</c>.</summary>
public sealed partial class CreateLinkDialog : FormXamlDialog
{
    private readonly Action<string, bool, bool> _accept;

    public CreateLinkDialog(IThemeService themeService, IServiceProvider services, CreateLinkModel model, Action<string, bool, bool> accept)
        : base("Create link", themeService)
    {
        ViewModel = model;
        _accept = accept;
        InitializeComponent(services, ViewModel);
    }

    public CreateLinkModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => LinkBox;

    protected override bool IsForm => true;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(Math.Clamp(Parent.ViewSize.Width - 8, 50, 90), Parent.ViewSize.Width), Math.Min(12, Parent.ViewSize.Height));

    public override bool Accept()
    {
        if (ViewModel.Validate() is not { } link)
        {
            return false;
        }
        _accept(link, ViewModel.IsHardLink, ViewModel.IsRelative);
        return true;
    }
}

/// <summary>Shift+F4: the name of a new, empty file in the active panel. Its layout is in <c>NewFileDialog.xaml</c>.</summary>
public sealed partial class NewFileDialog : FormXamlDialog
{
    private readonly Action<string> _accept;

    public NewFileDialog(IThemeService themeService, IServiceProvider services, NewFolderModel model, Action<string> accept)
        : base("Create file", themeService)
    {
        ViewModel = model;
        _accept = accept;
        InitializeComponent(services, ViewModel);
    }

    public NewFolderModel ViewModel { get; }

    protected override bool IsForm => true;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(60, Parent.ViewSize.Width), Math.Min(7, Parent.ViewSize.Height));

    public override bool Accept()
    {
        if (ViewModel.Validate() is not { } name)
        {
            return false;
        }
        _accept(name);
        return true;
    }
}

/// <summary>File > Labels: a colour and tags for the marked items or the one under the cursor. Its layout is in <c>FileLabelsDialog.xaml</c>.</summary>
public sealed partial class FileLabelsDialog : FormXamlDialog
{
    private readonly Action<Func<iTerminal.Application.Services.Labels.FileLabel, iTerminal.Application.Services.Labels.FileLabel>> _accept;

    public FileLabelsDialog(IThemeService themeService, IServiceProvider services, FileLabelsModel model,
        Action<Func<iTerminal.Application.Services.Labels.FileLabel, iTerminal.Application.Services.Labels.FileLabel>> accept)
        : base("Colour labels and tags", themeService)
    {
        ViewModel = model;
        _accept = accept;
        InitializeComponent(services, ViewModel);
    }

    public FileLabelsModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => TagsBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(70, Parent.ViewSize.Width), Math.Min(8, Parent.ViewSize.Height));

    public override bool Accept()
    {
        if (ViewModel.Change() is not { } change)
        {
            return false;
        }
        _accept(change);
        return true;
    }
}

/// <summary>File > Filter by label: the colour and tag the active panel's files must have. Its layout is in <c>LabelFilterDialog.xaml</c>.</summary>
public sealed partial class LabelFilterDialog : FormXamlDialog
{
    private readonly Action<iTerminal.Presentation.Services.Labels.LabelFilter> _accept;

    public LabelFilterDialog(IThemeService themeService, IServiceProvider services, LabelFilterModel model, Action<iTerminal.Presentation.Services.Labels.LabelFilter> accept)
        : base("Filter by label", themeService)
    {
        ViewModel = model;
        _accept = accept;
        InitializeComponent(services, ViewModel);
    }

    public LabelFilterModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => ColourBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(70, Parent.ViewSize.Width), Math.Min(8, Parent.ViewSize.Height));

    public override bool Accept()
    {
        if (ViewModel.Filter() is not { } filter)
        {
            return false;
        }
        _accept(filter);
        return true;
    }
}

/// <summary>
/// File > Multi-rename: a pattern, Find and Replace for the marked rows or the one under the cursor, with a live preview. The preview is
/// read, not chosen, so it takes no focus and Enter always renames. Its layout is in <c>MultiRenameDialog.xaml</c>.
/// </summary>
public sealed partial class MultiRenameDialog : FormXamlDialog
{
    private readonly Action<IReadOnlyList<iTerminal.Application.Rename.RenameRow>> _accept;

    public MultiRenameDialog(IThemeService themeService, IServiceProvider services, MultiRenameModel model, Action<IReadOnlyList<iTerminal.Application.Rename.RenameRow>> accept)
        : base(iConsole.Localization.UiText.Get("Dialog.MultiRename", "Multi-rename"), themeService)
    {
        ViewModel = model;
        _accept = accept;
        InitializeComponent(services, ViewModel);
        // A preview is read, not chosen: a focusable list would take Enter ahead of the Rename button.
        PreviewList.CanFocus = false;
    }

    public MultiRenameModel ViewModel { get; }

    protected override bool IsForm => true;

    protected override int FormTop => 1;

    protected override iConsole.Controls.IControl? InitialFocus => PatternBox;

    protected override Size? PreferredSize => Parent is null ? null
        : new Size(Math.Clamp((int)Parent.ViewSize.Width - 8, 60, 110), Math.Clamp((int)Parent.ViewSize.Height - 4, 18, 34));

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Enter", iConsole.Localization.UiText.Get("DialogHint.MultiRename", "Rename the files shown in the preview"));
        yield return ("Esc", iConsole.Localization.UiText.Get("DialogHint.CloseWithoutChanging", "Close without changing anything"));
    }

    public override bool Accept()
    {
        if (ViewModel.Accept() is not { } renames)
        {
            return false;
        }
        _accept(renames);
        return true;
    }
}

/// <summary>
/// Synchronises the two panels' folders: the first Enter compares them and lists the plan, the next runs it (a plan with deletions asks for
/// one more). The plan is read on the idle passes, as the comparison runs in the background. Its layout is in <c>SyncDialog.xaml</c>.
/// </summary>
public sealed partial class SyncDialog : FormXamlDialog
{
    private readonly Action<iTerminal.Presentation.Services.Compare.SyncPlan> _run;

    public SyncDialog(IThemeService themeService, IServiceProvider services, SyncModel model, Action<iTerminal.Presentation.Services.Compare.SyncPlan> run)
        : base("Synchronize folders", themeService)
    {
        ViewModel = model;
        _run = run;
        InitializeComponent(services, ViewModel);
    }

    public SyncModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => DirectionBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(100, Parent.ViewSize.Width), Math.Min(22, Parent.ViewSize.Height));

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override bool Accept()
    {
        if (ViewModel.IsBusy || ViewModel.Confirm() is not { } plan)
        {
            return false;
        }
        _run(plan);
        return true;
    }
}

/// <summary>
/// Shift+F2: compares the panels' folders. The first Enter compares in the background and lists the differences; the next marks in each
/// panel what that side has newer, and closes. Its layout is in <c>CompareDialog.xaml</c>.
/// </summary>
public sealed partial class CompareDialog : FormXamlDialog
{
    private readonly Action<iTerminal.Presentation.Services.Compare.CompareResult> _mark;

    public CompareDialog(IThemeService themeService, IServiceProvider services, CompareModel model, Action<iTerminal.Presentation.Services.Compare.CompareResult> mark)
        : base("Compare folders", themeService)
    {
        ViewModel = model;
        _mark = mark;
        InitializeComponent(services, ViewModel);
    }

    public CompareModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => ModeBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(100, Parent.ViewSize.Width), Math.Min(22, Parent.ViewSize.Height));

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override bool Accept()
    {
        if (ViewModel.Confirm() is not { } result)
        {
            return false;
        }
        _mark(result);
        return true;
    }
}

/// <summary>Alt+F5: the archive the marked rows are packed into, its format and level. Its layout is in <c>CompressDialog.xaml</c>.</summary>
public sealed partial class CompressDialog : FormXamlDialog
{
    private readonly Action<string, iTerminal.Application.Services.Archives.CompressionOptions> _accept;

    public CompressDialog(IThemeService themeService, IServiceProvider services, CompressModel model, Action<string, iTerminal.Application.Services.Archives.CompressionOptions> accept)
        : base(model.Title, themeService)
    {
        ViewModel = model;
        _accept = accept;
        InitializeComponent(services, ViewModel);
        AddFields();
        LevelSlider.ValueChanged += (_, _) => ViewModel.Level = (int)LevelSlider.Value;
        ViewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(CompressModel.Level))
            {
                ShowLevel();
            }
        };
        ShowLevel();
    }

    public CompressModel ViewModel { get; }

    protected override bool IsForm => true;

    protected override iConsole.Controls.IControl? InitialFocus => PathBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(76, Parent.ViewSize.Width), Math.Min(17, Parent.ViewSize.Height));

    public override bool Accept()
    {
        if (ViewModel.Validate() is not { } archive)
        {
            return false;
        }
        _accept(archive.Path, archive.Options);
        return true;
    }

    /// <summary>The question about an existing archive takes the next key first: y replaces it, any other keeps it.</summary>
    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (ViewModel.IsAsking && keyEvent.KeyPressType == KeyPressType.Down)
        {
            var replace = char.ToLowerInvariant(keyEvent.KeyChar) == 'y';
            ViewModel.Answer(replace);
            if (replace && Accept())
            {
                Close();
            }
            return true;
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    /// <summary>The fields are declared in the markup, and go under the form's aligned captions here.</summary>
    private void AddFields()
    {
        var panel = (iConsole.Controls.StackPanel)Root!;
        foreach (var (caption, field) in new (string, iConsole.Controls.IControl)[]
        {
            (iConsole.Localization.UiText.Get("Form.Archive", "Archive"), PathBox),
            (iConsole.Localization.UiText.Get("Form.Format", "Format"), FormatBox),
            (iConsole.Localization.UiText.Get("Form.Level", "Level"), LevelSlider),
            (iConsole.Localization.UiText.Get("Form.Password", "Password"), PasswordField),
            (iConsole.Localization.UiText.Get("Form.Confirm", "Confirm"), ConfirmField),
            (iConsole.Localization.UiText.Get("Form.Encryption", "Encryption"), EncryptionBox),
        })
        {
            panel.Remove(field);
            field.ViewSize = new Size(field.ViewSize.Width, 1);
            Form.AddField(caption, field);
        }
    }

    private void ShowLevel()
    {
        var format = ViewModel.Format.Format;
        var level = ViewModel.Level;
        LevelSlider.Minimum = format.MinLevel;
        LevelSlider.Maximum = format.MaxLevel;
        LevelSlider.Value = level;
        LevelSlider.IsEnabled = format.HasLevels;
    }
}

/// <summary>Shift+F5: the folder the marked archives unpack into. Its layout is in <c>ExtractDialog.xaml</c>.</summary>
public sealed partial class ExtractDialog : FormXamlDialog
{
    private readonly Action<IReadOnlyList<(string Archive, string Folder)>, bool> _accept;

    public ExtractDialog(IThemeService themeService, IServiceProvider services, ExtractModel model, Action<IReadOnlyList<(string Archive, string Folder)>, bool> accept)
        : base(model.Title, themeService)
    {
        ViewModel = model;
        _accept = accept;
        InitializeComponent(services, ViewModel);
        Fields.Attach();
    }

    public ExtractModel ViewModel { get; }

    protected override bool IsForm => true;

    protected override iConsole.Controls.IControl? InitialFocus => TargetBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(76, Parent.ViewSize.Width), Math.Min(14, Parent.ViewSize.Height));

    public override bool Accept()
    {
        if (ViewModel.Validate() is not { } plan)
        {
            return false;
        }
        _accept(plan, ViewModel.Overwrite);
        return true;
    }
}

/// <summary>Shift+F12: the file's checksums, compared with a typed or written one. Its layout is in <c>ChecksumDialog.xaml</c>.</summary>
public sealed partial class ChecksumDialog : iConsole.Xaml.XamlDialog
{
    public ChecksumDialog(IThemeService themeService, IServiceProvider services, ChecksumModel model)
        : base("Checksums", themeService)
    {
        _services = services;
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public ChecksumModel ViewModel { get; }

    private readonly IServiceProvider _services;

    public override async Task<bool> HandleKeyEventAsync(iConsole.Data.KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == iConsole.Data.KeyPressType.Down && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.F3:
                    await ViewModel.CopyAsync(_services.GetRequiredService<ITextClipboardService>());
                    return true;
                case ConsoleKey.F4:
                    ViewModel.LookUp(_services.GetRequiredService<iTerminal.Application.Services.Reputation.IHashReputationService>(),
                        _services.GetService<iTerminal.Application.Services.IPasswordManager>());
                    return true;
                case ConsoleKey.F5:
                    await ViewModel.OpenPageAsync(_services.GetRequiredService<iTerminal.Application.Services.FileAssociations.IFileLauncher>());
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    protected override iConsole.Controls.IControl? InitialFocus => ExpectedBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(150, Parent.ViewSize.Width), Math.Min(12, Parent.ViewSize.Height));

    public override void OnInitializeCommands()
    {
        base.OnInitializeCommands();
        AddCommand(ViewModel.Write);
    }

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }
}

/// <summary>Ctrl+Shift+L: changes where a link leads. Its layout is in <c>EditLinkDialog.xaml</c>.</summary>
public sealed partial class EditLinkDialog : FormXamlDialog
{
    private readonly Action<Func<Task>> _save;

    public EditLinkDialog(IThemeService themeService, IServiceProvider services, EditLinkModel model, Action<Func<Task>> save)
        : base("Edit link", themeService)
    {
        ViewModel = model;
        _save = save;
        InitializeComponent(services, ViewModel);
    }

    public EditLinkModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => TargetBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(90, Parent.ViewSize.Width), Math.Min(9, Parent.ViewSize.Height));

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override bool Accept()
    {
        if (ViewModel.Validate() is not { } change)
        {
            return false;
        }
        _save(() => ViewModel.SaveAsync(change));
        return true;
    }
}
