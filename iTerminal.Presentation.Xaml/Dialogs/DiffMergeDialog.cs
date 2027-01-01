using iConsole.Controls.Diff;
using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Command > Diff/Merge files: two text files side by side, with the differences copied between them. Its layout is in <c>DiffMergeDialog.xaml</c>.</summary>
public sealed partial class DiffMergeDialog : XamlDialog
{
    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("N/P", "Jump to the next or previous difference");
        yield return ("F5", "Copy the difference under the cursor from the left file to the right one");
        yield return ("F6", "Copy the difference under the cursor from the right file to the left one");
        yield return ("U", "Undo the last copy");
        yield return ("F2", "Write the left file (asks first)");
        yield return ("Shift+F2", "Write the right file (asks first)");
    }

    public DiffMergeDialog(IThemeService themeService, IServiceProvider services, string left, string right)
        : base("Diff/Merge files", themeService)
    {
        ViewModel = new DiffMergeModel(left, right);
        InitializeComponent(services, ViewModel);
        ViewModel.Start();
    }

    public DiffMergeModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => RowView;

    /// <summary>The size: centred, two columns in from each side of the screen, and one row in from the top and the bottom.</summary>
    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Clamp((int)Parent.ViewSize.Width - 4, 60, 220), Math.Clamp((int)Parent.ViewSize.Height - 2, 12, 60));

    protected override void DrawChrome(iConsole.Buffers.IBuffer buffer)
    {
        base.DrawChrome(buffer);
        var colorScheme = ThemeService.CurrentColorScheme;
        GetColor(colorScheme, GetVisualState(), out var foreground, out _);
        BorderFooter.Draw(buffer, ZOrder, AbsolutePosition, ViewSize, colorScheme, foreground, ViewModel.Footer((int)ViewSize.Width - 4));
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        if (RowView.ViewSize.Width > 0)
        {
            ViewModel.Width = (int)RowView.ViewSize.Width;
        }
    }

    public override void OnIdle()
    {
        ViewModel.Tick();
        if (ViewModel.TakeRows(out var rows, out var cursorRow))
        {
            RowView.Rows = rows;
            if (cursorRow is { } at)
            {
                RowView.CursorRow = at;
            }
            ViewModel.NoteCursor(RowView.CurrentHunkNumber);
        }
        if (ViewModel.CloseRequested)
        {
            Close();
        }
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType != KeyPressType.Down)
        {
            return await base.HandleKeyEventAsync(keyEvent);
        }

        // A question waiting for an answer takes every key: Y says yes, any other key no.
        if (ViewModel.Prompt != MergePrompt.None)
        {
            ViewModel.Answer(keyEvent.ConsoleKey == ConsoleKey.Y && !keyEvent.Control && !keyEvent.Alt);
            return true;
        }

        if (keyEvent.ConsoleKey == ConsoleKey.Escape && !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift && ViewModel.HasUnsavedChanges)
        {
            ViewModel.RequestDiscard();
            return true;
        }

        if (!keyEvent.Control && !keyEvent.Alt)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.N when !keyEvent.Shift:
                    return Jump(next: true);
                case ConsoleKey.P when !keyEvent.Shift:
                    return Jump(next: false);
                case ConsoleKey.U when !keyEvent.Shift:
                    if (ViewModel.Undo())
                    {
                        ViewModel.NoteCursor(RowView.CurrentHunkNumber);
                    }
                    return true;
                case ConsoleKey.F5 when !keyEvent.Shift:
                    return Copy(MergeSide.Left);
                case ConsoleKey.F6 when !keyEvent.Shift:
                    return Copy(MergeSide.Right);
                case ConsoleKey.F2:
                    ViewModel.RequestSave(keyEvent.Shift ? MergeSide.Right : MergeSide.Left);
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    private bool Jump(bool next)
    {
        if (RowView.JumpToHunk(next))
        {
            ViewModel.NoteCursor(RowView.CurrentHunkNumber);
        }
        return true;
    }

    private bool Copy(MergeSide from)
    {
        if (ViewModel.CopyDifference(RowView.CursorRow, from))
        {
            // The rows are compared on a background task; the cursor is put back on the same place when they land.
            ViewModel.NoteCursor(0);
        }
        return true;
    }
}
