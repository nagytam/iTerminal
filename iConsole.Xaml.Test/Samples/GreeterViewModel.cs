using System.ComponentModel;
using System.Runtime.CompilerServices;
using iConsole.Commands;
using iConsole.Xaml.Test.Samples.Commands;

namespace iConsole.Xaml.Test.Samples;

/// <summary>
/// The data context of <c>Greeter.xaml</c>. Its properties are bound. Each button is bound to a command class of its own
/// (<see cref="GreetCommand"/>, <see cref="ClearCommand"/>), which supplies the button's title, hot key, action and enabled state.
/// </summary>
public sealed class GreeterViewModel : INotifyPropertyChanged
{
    private string _name = string.Empty;
    private string _greeting = string.Empty;

    public GreeterViewModel()
    {
        GreetCommand = new Commands.GreetCommand(this);
        ClearCommand = new Commands.ClearCommand(this);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Name
    {
        get => _name;
        set => Set(ref _name, value);
    }

    public string Greeting
    {
        get => _greeting;
        private set => Set(ref _greeting, value);
    }

    /// <summary>Read once, by a OneTime binding: it does not change while the screen is open.</summary>
    public string Hint => "F2 hello  F4 reset";

    public ICommand GreetCommand { get; }

    public ICommand ClearCommand { get; }

    public void Greet() => Greeting = Name.Length == 0 ? "Type a name first." : $"Hello, {Name}!";

    public void Clear()
    {
        Name = string.Empty;
        Greeting = string.Empty;
    }

    private void Set(ref string field, string value, [CallerMemberName] string? name = null)
    {
        if (field == value)
        {
            return;
        }
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
