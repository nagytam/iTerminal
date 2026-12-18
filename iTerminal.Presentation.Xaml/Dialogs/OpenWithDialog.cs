using iConsole.Buffers;
using iConsole.Data;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services.FileAssociations;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Shift+F3: the programs for the file under the cursor. Opening closes the dialog first and only then starts the program: a terminal
/// program takes the whole screen. Ins and F4 open <see cref="FileAssociationDialog"/> over it. Its layout is in <c>OpenWithDialog.xaml</c>.
/// </summary>
public sealed partial class OpenWithDialog : XamlDialog
{
    private readonly IServiceProvider _services;
    private readonly IFileAssociationService _associations;
    private readonly Func<iConsole.Dialogs.Dialog, Task> _show;
    private readonly Action<FileAssociation?> _open;

    public OpenWithDialog(IThemeService themeService, IServiceProvider services, IFileAssociationService associations, string filePath,
        Func<iConsole.Dialogs.Dialog, Task> show, Action<FileAssociation?> open,
        FileAssociationKind kind = FileAssociationKind.Open)
        : base(TitleFor(filePath, kind), themeService)
    {
        _services = services;
        _associations = associations;
        _show = show;
        _open = open;
        ViewModel = new OpenWithModel(associations, filePath, kind);
        InitializeComponent(services, ViewModel);
        ViewModel.Tick();
    }

    public OpenWithModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => ProgramList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(90, Parent.ViewSize.Width), Math.Min(16, Parent.ViewSize.Height));

    /// <summary>The title names the file, as the original's does: "Edit readme.txt with".</summary>
    private static string TitleFor(string filePath, FileAssociationKind kind) =>
        $"{(kind == FileAssociationKind.Edit ? "Edit" : "Open")} {Path.GetFileName(filePath)} with";

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Enter", "Open");
        yield return ("Ins", "Add");
        yield return ("F4", "Change");
        yield return ("Del", "Remove");
        yield return ("Space", "Default");
        yield return ("Esc", "Close");
    }

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    /// <summary>The keys sit in the bottom border, as the original sets them; the longer line names the keys of a row that is a program.</summary>
    protected override void DrawChrome(IBuffer buffer)
    {
        base.DrawChrome(buffer);
        var colorScheme = ThemeService.CurrentColorScheme;
        GetColor(colorScheme, GetVisualState(), out var foreground, out _);
        var width = (int)ViewSize.Width;
        var hints = ViewModel.Current?.Association is not null
            ? UiText.Get("OpenWith.FooterFull", " Enter:open  Ins:add  F4:change  Del:remove  Space:default  Esc:close ")
            : UiText.Get("OpenWith.FooterShort", " Enter:open  Ins:add  Esc:close ");
        var footer = hints.FitHints(Math.Max(0, width - 4));
        var bottom = Border.BottomLeft + Border.Horizontal.Repeat(width - 2) + Border.BottomRight;
        var bottomLine = new ConxelString(StringHelper.AlignCenter(bottom, footer), foreground, colorScheme.Background);
        buffer.Write(ZOrder, new Position(AbsolutePosition.X, AbsolutePosition.Y + ViewSize.Height - 1), new Size(bottomLine.Count, 1), bottomLine);
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType != KeyPressType.Down)
        {
            return await base.HandleKeyEventAsync(keyEvent);
        }
        var plain = !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift;
        if (ViewModel.IsAsking && keyEvent.ConsoleKey != ConsoleKey.Escape)
        {
            ViewModel.Answer(plain && char.ToLowerInvariant(keyEvent.KeyChar) == 'y');
            return true;
        }
        if (plain)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Enter when ViewModel.Current is { } row:
                    Close();
                    _open(row.Association);
                    return true;
                case ConsoleKey.Insert:
                    await _show(new FileAssociationDialog(ThemeService, _services, new FileAssociationModel(_associations, ViewModel.FileName, null, ViewModel.Kind)));
                    return true;
                case ConsoleKey.F4 when ViewModel.Current?.Association is { } program:
                    await _show(new FileAssociationDialog(ThemeService, _services, new FileAssociationModel(_associations, ViewModel.FileName, program)));
                    return true;
                case ConsoleKey.Delete:
                    ViewModel.AskRemove();
                    return true;
                case ConsoleKey.Spacebar:
                    ViewModel.MakeDefault();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }
}

/// <summary>Adds or changes a program of the Open with list. Its layout is in <c>FileAssociationDialog.xaml</c>.</summary>
public sealed partial class FileAssociationDialog : FormXamlDialog
{
    public FileAssociationDialog(IThemeService themeService, IServiceProvider services, FileAssociationModel model)
        : base("Program", themeService)
    {
        ViewModel = model;
        InitializeComponent(services, ViewModel);
    }

    public FileAssociationModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => CommandBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(80, Parent.ViewSize.Width), Math.Min(10, Parent.ViewSize.Height));

    public override bool Accept() => ViewModel.Save();
}
