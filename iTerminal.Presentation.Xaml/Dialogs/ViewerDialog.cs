using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Commands;
using iTerminal.Application.Services;
using iTerminal.Presentation.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// The F3 viewer: a file's text in a read-only text view, or its bytes in a hex dump that F4 switches to. Its layout is in
/// <c>ViewerDialog.xaml</c>.
/// </summary>
public sealed partial class ViewerDialog : XamlDialog
{
    private readonly IServiceProvider _services;

    /// <summary>The hex dump is filled from the file's bytes the first time it is shown; after that it keeps its place.</summary>
    private bool _hexLoaded;

    public ViewerDialog(IThemeService themeService, IServiceProvider services, string path)
        : base("View", themeService)
    {
        _services = services;
        ViewModel = new ViewerModel(services.GetRequiredService<IFileSystemService>(), services.GetRequiredService<iConsole.Services.IFileToTextConverterService>(), path);
        InitializeComponent(services, ViewModel);
        Search = new OpenSearchCommand(this, services, Text);
        FindNext = new iConsole.Commands.FindNextCommand(Text.SearchModel, Text.ScrollableModel);
        FindPrevious = new iConsole.Commands.FindPreviousCommand(Text.SearchModel, Text.ScrollableModel);
        GoToOffset = new GoToOffsetCommand(this);
        ToggleHex = new ViewerHexCommand(this);
    }

    /// <summary>F7: asks for a text to find.</summary>
    public iConsole.Commands.ICommand Search { get; }

    /// <summary>F3: the next hit of the last search.</summary>
    public iConsole.Commands.ICommand FindNext { get; }

    /// <summary>Ctrl+F3: the previous hit of the last search.</summary>
    public iConsole.Commands.ICommand FindPrevious { get; }

    /// <summary>F5: asks for a byte offset and goes to it: the line it falls on in the text, the exact byte in the hex dump.</summary>
    public iConsole.Commands.ICommand GoToOffset { get; }

    /// <summary>F4: switches between the text and the hex dump of the file's bytes.</summary>
    public iConsole.Commands.ICommand ToggleHex { get; }

    public ViewerModel ViewModel { get; }

    /// <summary>True while the file is shown as a hex dump instead of text (F4 toggles).</summary>
    public bool IsHexMode { get; private set; }

    public override void OnInitializeCommands()
    {
        base.OnInitializeCommands();
        AddCommand(Search);
        AddCommand(FindNext);
        AddCommand(FindPrevious);
        AddCommand(GoToOffset);
        AddCommand(ToggleHex);
    }

    public override async Task ShowAsync()
    {
        await base.ShowAsync();
        // ShowAsync makes every child visible; the hex dump is on demand, so it is hidden again and the text keeps the keyboard.
        IsHexMode = false;
        ViewModel.HexView = false;
        Hex.ResetFocus();
        Hex.IsVisible = false;
        Text.IsVisible = true;
        Text.SetFocus();
        RelayoutRoot();
    }

    public override async Task OnInitializeAsync()
    {
        await base.OnInitializeAsync();
        var lines = await ViewModel.LoadAsync();
        var list = new iConsole.Data.ConcurrentList<string>();
        list.ReplaceAll(lines);
        Text.TextModel.Lines = list;
        // The language comes from the file's name: a source file is coloured, a document or a log is plain text.
        Text.Syntax = SyntaxHighlightingService.Default.FindByFile(ViewModel.FilePath);
        Text.TextModel.TriggerPropertyChanged();
    }

    public override void OnIdle()
    {
        if (IsHexMode)
        {
            ShowHexStatus();
        }
        base.OnIdle();
    }

    /// <summary>F4: shows the file's bytes in the hex dump, or the text again. The hex dump opens at the top of the file.</summary>
    public Task ToggleHexModeAsync()
    {
        if (!IsHexMode && !_hexLoaded)
        {
            Hex.Load(ViewModel.Bytes);
            _hexLoaded = true;
        }

        IsHexMode = !IsHexMode;
        ViewModel.HexView = IsHexMode;
        Text.IsVisible = !IsHexMode;
        Hex.IsVisible = IsHexMode;
        if (IsHexMode)
        {
            Text.ResetFocus();
            Hex.SetFocus();
            ShowHexStatus();
        }
        else
        {
            Hex.ResetFocus();
            Text.SetFocus();
            ViewModel.Status = ViewModel.TextStatus;
        }

        RelayoutRoot();
        StateHasChanged();
        return Task.CompletedTask;
    }

    /// <summary>The hex view's status: its length, the offset of the byte under the cursor, and the keys it takes.</summary>
    private void ShowHexStatus() =>
        ViewModel.Status = $"{Hex.Length} bytes   Offset 0x{Hex.CursorOffset:X8}   F4 Text   F5 Offset   Esc Close";

    /// <summary>
    /// F5: the go-to-offset box over the viewer. In the text the offset goes to the line it falls on; in the hex dump the cursor goes to the
    /// byte itself.
    /// </summary>
    public Task ShowGoToOffsetAsync()
    {
        var theme = _services.GetRequiredService<IThemeService>();
        Action<long> goTo = IsHexMode
            ? offset => Hex.ShowOffset(offset)
            : offset => Text.ShowLine(ViewModel.LineOf(offset), 0);
        return ShowDialogAsync(new GoToOffsetDialog(theme, _services, goTo));
    }

    /// <summary>The root of the markup is laid out again, so a view that was hidden takes the room of the one that is shown.</summary>
    private void RelayoutRoot() => Root?.OnInitializeLayout();

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("F4", IsHexMode ? "Text view" : "Hex view");
        yield return ("F5", "Go to offset");
    }
}
