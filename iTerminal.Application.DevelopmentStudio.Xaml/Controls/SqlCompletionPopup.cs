using iConsole.Controls;
using iConsole.Data;
using iConsole.Model;
using iConsole.Services;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Controls;

/// <summary>
/// The completion list under the SQL editor's cursor. It floats in a non-modal popup, so the editor keeps the keyboard; the dialog
/// routes Up, Down, Enter, Tab and Esc to it. It is an <see cref="ITransientOverlayHost"/>, so Esc takes this list down before it
/// can close the dialog, and typing brings it back.
/// </summary>
public sealed class SqlCompletionPopup : ITransientOverlayHost
{
    private const int Width = 40;
    private const int VisibleRows = 8;

    private readonly ConcurrentObservableCollection<string> _labels = [];
    private readonly ListBox<string> _list;
    private readonly Popup _popup;

    public SqlCompletionPopup(IThemeService themeService)
    {
        _list = new ListBox<string>(new ListBoxModel<string>(_labels), themeService)
        {
            ViewSize = new Size(Width, VisibleRows),
        };
        _popup = new Popup(themeService)
        {
            Modal = false,
            HasBorder = true,
            CloseOnOutsideClick = false,
            CloseOnEscape = false,
            ViewSize = new Size(Width + 2, VisibleRows + 2),
        };
        _popup.SetContent(_list);
    }

    /// <inheritdoc/>
    public bool IsOverlayOpen => _popup.IsOpen;

    public bool IsOpen => _popup.IsOpen;

    /// <summary>The row the list is highlighting, counted from the first.</summary>
    public int SelectedIndex => (int)_list.ScrollableModel.CursorPosition.Y;

    /// <inheritdoc/>
    public void CloseOverlay() => Hide();

    /// <summary>
    /// Opens the list under the cursor. <paramref name="cursor"/> is the cursor's column and row on <paramref name="owner"/>, and the
    /// list opens on the row below it. A list that is already open is only given the new labels.
    /// </summary>
    public async Task ShowAsync(IControl owner, (int Column, int Row) cursor, IReadOnlyList<string> labels)
    {
        SetLabels(labels);
        if (IsOpen)
        {
            return;
        }

        var anchor = new Position(owner.AbsolutePosition.X + cursor.Column, owner.AbsolutePosition.Y + cursor.Row + 1);
        await _popup.ShowAtAsync(owner, anchor);
    }

    /// <summary>Gives the open list new labels, for the text typed since it opened. The highlight goes back to the first row.</summary>
    public void Update(IReadOnlyList<string> labels) => SetLabels(labels);

    /// <summary>Moves the highlight by <paramref name="delta"/> rows, stopping at the first and the last.</summary>
    public void Move(int delta)
    {
        long last = Math.Max(0, _labels.Count - 1);
        _list.ScrollableModel.CursorPosition.Y = Math.Clamp(_list.ScrollableModel.CursorPosition.Y + delta, 0, last);
    }

    public void Hide()
    {
        if (_popup.IsOpen)
        {
            _popup.Close();
        }
    }

    private void SetLabels(IReadOnlyList<string> labels)
    {
        _labels.ReplaceAll(labels.ToList());
        _list.ScrollableModel.CursorPosition.Y = 0;
    }
}
