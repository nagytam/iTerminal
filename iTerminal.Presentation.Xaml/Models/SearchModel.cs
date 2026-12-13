using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>What the search dialog asks for: the text, whether it is a regular expression, whether case must match, and why a search could not run.</summary>
public sealed class SearchModel : INotifyPropertyChanged
{
    private string _search = string.Empty;
    private bool _useRegex;
    private bool _matchCase = true;
    private string _error = string.Empty;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Search
    {
        get => _search;
        set
        {
            if (Set(ref _search, value))
            {
                // Typing is the answer to what the message said.
                Error = string.Empty;
            }
        }
    }

    public bool UseRegex
    {
        get => _useRegex;
        set => Set(ref _useRegex, value);
    }

    /// <summary>Upper and lower case must match: on by default, as in the original search.</summary>
    public bool MatchCase
    {
        get => _matchCase;
        set => Set(ref _matchCase, value);
    }

    /// <summary>Empty, or why the search could not run, such as a pattern that does not compile.</summary>
    public string Error
    {
        get => _error;
        set => Set(ref _error, value);
    }

    public string Footer => "Enter search   Tab next field   Esc cancel";

    private bool Set<T>(ref T field, T value, [CallerMemberName] string name = "")
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        return true;
    }
}
