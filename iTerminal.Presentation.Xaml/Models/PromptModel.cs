namespace iTerminal.Presentation.Xaml.Models;

/// <summary>One line of text asked for.</summary>
public sealed class PromptModel(string label, string text = "") : ObservableModel
{
    private string _text = text;

    public string Label { get; } = label;

    public string Text { get => _text; set => Set(ref _text, value); }
}
