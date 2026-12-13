using iConsole.Commands;
using iConsole.Markup;

namespace iConsole.Xaml.Test.Samples;

/// <summary>
/// The data context of <c>Meter.xaml</c>, built on <see cref="DependencyObject"/>: its properties are dependency properties, and their
/// changes reach the bindings through <c>PropertyChanged</c>, which the base raises.
/// </summary>
public sealed class MeterModel : DependencyObject
{
    public static readonly DependencyProperty NameProperty = DependencyProperty.Register(nameof(Name), typeof(string), typeof(MeterModel), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty LevelProperty = DependencyProperty.Register(nameof(Level), typeof(int), typeof(MeterModel));

    public static readonly DependencyProperty EditsProperty = DependencyProperty.Register(nameof(Edits), typeof(int), typeof(MeterModel));

    public static readonly DependencyProperty LogProperty = DependencyProperty.Register(nameof(Log), typeof(string), typeof(MeterModel), new PropertyMetadata(string.Empty));

    public MeterModel()
    {
        SubmitCommand = new SampleCommand("Submit", text => Log = $"Submitted: {text}");
    }

    public string Name
    {
        get => (string)GetValue(NameProperty)!;
        set => SetValue(NameProperty, value);
    }

    public int Level
    {
        get => (int)GetValue(LevelProperty)!;
        set => SetValue(LevelProperty, value);
    }

    public int Edits
    {
        get => (int)GetValue(EditsProperty)!;
        set => SetValue(EditsProperty, value);
    }

    public string Log
    {
        get => (string)GetValue(LogProperty)!;
        set => SetValue(LogProperty, value);
    }

    /// <summary>Run by the name box's Submitted event, bound in markup: Submitted="{Binding SubmitCommand}".</summary>
    public ICommand SubmitCommand { get; }
}

/// <summary>A command that runs an action with its parameter, for the sample's events.</summary>
public sealed class SampleCommand(string title, Action<object?> action, Data.Key? key = null) : Command
{
    public override string Title => title;

    public override Data.Key? Key { get; init; } = key;

    public override Task ExecuteAsync(object? args)
    {
        action(args);
        return Task.CompletedTask;
    }
}
