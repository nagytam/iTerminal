using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>The base of the pages' view models: <see cref="INotifyPropertyChanged"/>, so the generated bindings follow every change.</summary>
public abstract class ObservableModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Stores a new value and raises the change; false, and nothing raised, when the value is the same.</summary>
    protected bool Set<T>(ref T field, T value, [CallerMemberName] string name = "")
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }
        field = value;
        OnPropertyChanged(name);
        return true;
    }

    /// <summary>Raises the change of a property, for one computed from others.</summary>
    protected void OnPropertyChanged([CallerMemberName] string name = "") => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
