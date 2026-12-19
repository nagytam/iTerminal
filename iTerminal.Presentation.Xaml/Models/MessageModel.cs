namespace iTerminal.Presentation.Xaml.Models;

/// <summary>The text of a message for the user, and the line that says how to close it.</summary>
public sealed class MessageModel(string text)
{
    public string Text { get; } = text;

    public string Footer => "Esc to close";
}
