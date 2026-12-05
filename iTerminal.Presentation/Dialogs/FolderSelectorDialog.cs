using iConsole.Buffers;
using iConsole.Commands;
using iConsole.Controls.Tabs;
using iConsole.Data;
using iConsole.Dialogs;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Interfaces;
using iConsole.Services;
using iTerminal.Presentation.Model;
using iTerminal.Domain.Model;
using iTerminal.Presentation.Services;
using iTerminal.Application.Services;
using iTerminal.Application.Services.Remote;

namespace iTerminal.Presentation.Dialogs;

/// <summary>
/// Ctrl+F1 — "where do you want to go?". Nine pages, one per way of naming a folder, and the same
/// three keys on every one of them: the arrows move, Enter goes, Esc cancels. Ctrl+Up/Ctrl+Down (or
/// Alt, or Ctrl, and the number in a page's name) changes page; the arrows alone are left to the page's own
/// list, which is the only thing that makes the lists usable.
///
/// <b>Esc closes it at any time</b>, from any page, whatever is focused — and where the page has a
/// sub-state on screen, Esc peels that off first: one press takes down a suggestion list on the Path
/// or SSH page, the next closes the selector. That is inherited rather than implemented here
/// (<see cref="Dialog.HandleKeyEventAsync"/> claims Esc ahead of the children and dismisses an open
/// <c>ITransientOverlayHost</c> before it closes), but it is the promise the dialog makes on its own
/// border, so it is pinned down by <c>FolderSelectorDialogTest</c> rather than left to the base class.
///
/// <b>Selecting a page puts the cursor on that page's first control</b>, which is what makes the
/// arrows work the moment a page comes up and is why every page lists its list or its text box before
/// its buttons — <c>Tab.SwitchToPage</c> focuses the page, and a page cannot hold focus itself.
/// </summary>
public class FolderSelectorDialog : Dialog
{
    private Tab _tab { get; set; }

    /// <summary>The pages, in tab order. Exposed so a test can drive a page without reaching
    /// through <see cref="Tab.TabPages"/> and casting.</summary>
    public IReadOnlyList<FolderSelectorTabPage> TabPages { get; }

    public FolderSelectorDialog(
        IContentModelService contentModelService,
        FolderHistoryService folderHistoryService,
        DriveInfoModel driveInfoModel,
        FolderIndexModel folderIndexModel,
        IBeepService beepService,
        IDateTimeProviderService dateTimeProviderService,
        ISettingsService settingsService,
        IFrequentExecutionGuardService frequentExecutionGuardService,
        IThemeService themeService,
        INetworkDiscoveryService networkDiscoveryService,
        INetworkProfileService networkProfileService,
        IRemoteConnectionService remoteConnectionService,
        IPasswordManager passwordManager,
        IPromptService? promptService,
        HelpDialog? helpDialog = null)
        : base(nameof(FolderSelectorDialog), themeService)
    {
        Title = iConsole.Localization.UiText.Get("Dialog.FolderSelector", "Folder Selector");

        _tab = new Tab(themeService) { Orientation = Orientation.Vertical };
        AddControl(_tab);

        TabPages =
        [
            new FolderSelectorFavouritesTabPage(contentModelService, settingsService, themeService),
            new FolderSelectorDrivesTabPage(driveInfoModel, contentModelService, themeService),
            new FolderSelectorHistoryTabPage(folderHistoryService, contentModelService, themeService),
            new FolderSelectorSpecialFoldersTabPage(contentModelService, themeService),
            new FolderSelectorFolderTreeTabPage(contentModelService, folderIndexModel, frequentExecutionGuardService, themeService),
            new FolderSelectorRemoteShellTabPage(contentModelService, beepService, dateTimeProviderService, settingsService, frequentExecutionGuardService, themeService),
            new FolderSelectorPathTabPage(contentModelService, folderHistoryService, beepService, dateTimeProviderService, settingsService, themeService),
            new FolderSelectorSmbTabPage(networkDiscoveryService, networkProfileService, contentModelService, passwordManager, promptService, themeService),
            new FolderSelectorRemoteFilesTabPage(networkProfileService, remoteConnectionService, contentModelService, beepService, dateTimeProviderService, themeService),
        ];

        foreach (var tabPage in TabPages)
        {
            _tab.AddTabPage(tabPage);
        }

        // F1 works inside any modal control through KeyboardEventConsumerJob's fallback, but only
        // when nothing swallowed the key first. Binding it here means the dialog advertises its own
        // help rather than depending on that, and lets a test press F1 without a Desktop.
        if (helpDialog is not null)
        {
            AddCommand(new HelpDialogCommand(helpDialog));
        }
    }

    public override void OnInitializeLayout()
    {
        if (Parent != null)
        {
            CenterInParent(Parent.ViewSize * 0.8);
        }

        _tab.Position = new Position(1, 1);
        _tab.ViewSize = new Size(Math.Max(0, ViewSize.Width - 2), Math.Max(0, ViewSize.Height - 2));

        base.OnInitializeLayout();
    }

    /// <summary>
    /// The keys that apply on every page, on the bottom border. The pages themselves have no room
    /// for it — each one is a full-height list — and a dialog whose whole job is navigation should
    /// not need F1 pressed before it says how to navigate.
    /// </summary>
    public static string GetFooter() => GetFooter(int.MaxValue);

    /// <summary>
    /// The footer for a border <paramref name="maxWidth"/> wide. Hints that do not fit are left out whole,
    /// paging first, then moving — shrinking the line cut the last words of a hint mid-word ("C...page").
    /// Go, help and cancel stay.
    /// </summary>
    public static string GetFooter(int maxWidth)
    {
        string go = iConsole.Localization.UiText.Get("FolderSelector.HintGo", "Enter go"), move = iConsole.Localization.UiText.Get("FolderSelector.HintMove", "Up/Down move"), page = iConsole.Localization.UiText.Get("FolderSelector.HintPage", "Ctrl+Up/Down page");
        string[] hints = [go, move, page, iConsole.Localization.UiText.Get("FolderSelector.HintHelp", "F1 help"), iConsole.Localization.UiText.Get("FolderSelector.HintCancel", "Esc cancel")];
        List<string> kept = [.. hints];
        string Join() => " " + string.Join(" " + Border.Vertical + " ", kept) + " ";
        foreach (string drop in new[] { page, move })
        {
            if (Join().Length <= maxWidth)
            {
                break;
            }
            kept.Remove(drop);
        }

        return Join();
    }

    protected override void DrawChrome(IBuffer buffer)
    {
        base.DrawChrome(buffer);

        // Drawn over the border base.DrawChrome just laid down, because PopUpWindow always passes an
        // empty footer. StringHelper.AlignCenter drops a footer longer than the line whole — the
        // border would silently lose its key hints — so it is shrunk to fit first.
        var colorScheme = ThemeService.CurrentColorScheme;
        GetColor(colorScheme, GetVisualState(), out var foreground, out _);
        var footer = GetFooter(Math.Max(0, (int)ViewSize.Width - 4)).Shrink(Math.Max(0, (int)ViewSize.Width - 4));
        if (string.IsNullOrEmpty(footer))
        {
            return;
        }
        var line = Border.BottomLeft + Border.Horizontal.Repeat((int)ViewSize.Width - 2) + Border.BottomRight;
        line = StringHelper.AlignCenter(line, footer);
        var lineString = new ConxelString(line, foreground, colorScheme.Background);
        buffer.Write(ZOrder,
            new Position(AbsolutePosition.X, AbsolutePosition.Y + ViewSize.Height - 1),
            new Size(lineString.Count, 1),
            lineString);
    }

    /// <summary>
    /// Alt+&lt;digit&gt; jumps to a page exactly as Ctrl+&lt;digit&gt; does. A legacy terminal has no byte for
    /// Ctrl+0, Ctrl+1 or Ctrl+9 (it sends the digit itself) and sends Ctrl+2 to Ctrl+8 as control bytes
    /// that the input decoder does not name a digit for, so the Ctrl form only arrives on a terminal with
    /// the Kitty keyboard protocol or on the Windows console. Alt+digit arrives as ESC followed by the
    /// digit on every terminal, so it is turned into the Ctrl form here, ahead of the children: a focused
    /// text box on the Path page would otherwise type the digit before the page jump was offered.
    /// </summary>
    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.Alt && !keyEvent.Control && !keyEvent.Shift
            && keyEvent.ConsoleKey is >= ConsoleKey.D0 and <= ConsoleKey.D8)
        {
            keyEvent = new KeyEvent(keyEvent.KeyChar, keyEvent.ConsoleKey, shift: false, alt: false, control: true);
        }

        // The tab strip is vertical, so its page keys are Ctrl+Up / Ctrl+Down. Ctrl+Left / Ctrl+Right are
        // the same two steps, read as previous / next. The dialog maps them here rather than in Tab, which
        // would take Ctrl+Left / Ctrl+Right from every vertical tab control in the app, word jumps included.
        // Only the Path page's text box loses the word jump here, because the key now switches pages first.
        if (keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift
            && (keyEvent.ConsoleKey is ConsoleKey.LeftArrow or ConsoleKey.RightArrow))
        {
            var arrow = keyEvent.ConsoleKey is ConsoleKey.LeftArrow ? ConsoleKey.UpArrow : ConsoleKey.DownArrow;
            keyEvent = new KeyEvent(keyEvent.KeyChar, arrow, shift: false, alt: false, control: true);
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Enter", iConsole.Localization.UiText.Get("FolderSelector.Hint.Enter", "Go to the folder the focused page has under its cursor, and close."));
        yield return ("Esc", iConsole.Localization.UiText.Get("FolderSelector.Hint.Esc", "Dismiss the suggestion list if one is up, otherwise close without navigating."));
        yield return ("Ctrl+Up / Ctrl+Down / Ctrl+Left / Ctrl+Right",iConsole.Localization.UiText.Get("FolderSelector.Hint.PageSwitch", "Move to the previous / next page of the selector."));
        yield return ("Alt+0 … Alt+8 / Ctrl+0 … Ctrl+8", iConsole.Localization.UiText.Get("FolderSelector.Hint.JumpPage", "Jump straight to a page by the number in its name, cursor on its first control."));
        yield return ("Tab / Shift+Tab", iConsole.Localization.UiText.Get("FolderSelector.Hint.TabFocusedPage", "Move between the focused page's list and its buttons."));
    }
}
