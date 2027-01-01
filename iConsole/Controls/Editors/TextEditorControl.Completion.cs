namespace iConsole.Controls.Editors;

/// <summary>
/// What a completion list needs from the editor: the text and the cursor as offsets into it, the cursor's place on screen, and
/// an undoable way to replace the word being typed. The list itself lives with the dialog that owns the editor.
/// </summary>
public partial class TextEditorControl
{
    /// <summary>The whole text, lines joined with line feeds.</summary>
    public string AllText => string.Join('\n', TextModel.Lines.AsArray());

    /// <summary>The number of characters from the start of the text to the cursor.</summary>
    public int CursorOffset
    {
        get
        {
            var lines = TextModel.Lines;
            if (lines.Count == 0)
            {
                return 0;
            }

            var row = (int)Math.Clamp(ScrollableModel.CursorPosition.Y, 0, lines.Count - 1);
            var offset = 0;
            for (var i = 0; i < row; i++)
            {
                offset += lines[i].Length + 1;
            }

            return offset + (int)Math.Min(ScrollableModel.CursorPosition.X, lines[row].Length);
        }
    }

    /// <summary>The cursor's column and row on the editor's own screen area, which is where a list that points at it opens.</summary>
    public (int Column, int Row) CursorOnScreen =>
        ((int)(ScrollableModel.CursorPosition.X - ScrollableModel.ScrollPosition.X),
         (int)(ScrollableModel.CursorPosition.Y - ScrollableModel.ScrollPosition.Y));

    /// <summary>
    /// Replaces the <paramref name="length"/> characters before the cursor with <paramref name="text"/>, as one edit that Undo
    /// takes back. Nothing changes when the text is read-only, a selection is up, or there are fewer characters before the cursor.
    /// </summary>
    public bool ReplaceBeforeCursor(int length, string text)
    {
        var lines = TextModel.Lines;
        if (IsReadOnly || HasSelection || length < 0 || lines.Count == 0)
        {
            return false;
        }

        var row = (int)Math.Clamp(ScrollableModel.CursorPosition.Y, 0, lines.Count - 1);
        var line = lines[row];
        var column = (int)Math.Min(ScrollableModel.CursorPosition.X, line.Length);
        if (length > column)
        {
            return false;
        }

        var before = Capture();
        lines[row] = line[..(column - length)] + text + line[column..];
        ScrollableModel.CursorPosition.X = column - length + text.Length;
        IsDirty = true;
        TextModel.TriggerPropertyChanged();
        Refresh();
        KeepCursorInText();
        RecordEdit(before, isTyping: false);
        return true;
    }
}
