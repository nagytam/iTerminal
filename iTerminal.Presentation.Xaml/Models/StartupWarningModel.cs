using iConsole.Data;
using iConsole.Helper;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// The start-up warnings (a second instance holding the database, a schema reset, …), shown over the panels once the screen is up.
/// Each warning is wrapped, not cut: the half that would be cut is usually the half saying what to do. When this instance runs in
/// memory because another one holds the database, K stops the other one, on a background task, since it waits for it to exit; the
/// offer's line then says how that went.
/// </summary>
public sealed class StartupWarningModel(IReadOnlyList<string> warnings, Func<string?>? stopOtherInstance) : ObservableModel
{
    private int _width = 76;
    private string _offer = stopOtherInstance is null ? string.Empty : "Press K to stop the other instance and remove its lock file.";
    private Task<string?>? _stopping;
    private bool _stopStarted;
    private IReadOnlyList<string> _lines = [];

    public IReadOnlyList<string> Lines
    {
        get
        {
            if (_lines.Count == 0)
            {
                _lines = Wrap();
            }
            return _lines;
        }
        private set => Set(ref _lines, value);
    }

    /// <summary>The width the text is wrapped to; the dialog sets it once it knows the screen's.</summary>
    public int Width
    {
        get => _width;
        set
        {
            var width = Math.Max(10, value);
            if (width != _width)
            {
                _width = width;
                Lines = Wrap();
            }
        }
    }

    public bool CanStopOther => stopOtherInstance is not null;

    public string Hint => CanStopOther ? "Enter or Esc continue  K stop the other instance" : "Enter or Esc to continue";

    /// <summary>K: starts stopping the other instance, once.</summary>
    public bool StopOther()
    {
        if (stopOtherInstance is null || _stopStarted)
        {
            return false;
        }
        _stopStarted = true;
        _offer = "Stopping the other instance…";
        Lines = Wrap();
        _stopping = Task.Run(stopOtherInstance);
        return true;
    }

    public void Tick()
    {
        if (_stopping is not { IsCompleted: true } stopping)
        {
            return;
        }
        _stopping = null;
        var error = stopping.IsFaulted ? stopping.Exception?.GetBaseException().Message : stopping.Result;
        _offer = error is null
            ? "The other instance was stopped. Restart iTerminal to use the saved database."
            : $"The other instance could not be stopped: {error}";
        Lines = Wrap();
    }

    private List<string> Wrap()
    {
        var lines = new List<string>();
        foreach (var warning in _offer.Length > 0 ? warnings.Append(_offer) : warnings)
        {
            var wrapped = (warning ?? string.Empty).WrapWords(_width);
            lines.AddRange(wrapped.Count == 0 ? [string.Empty] : wrapped);
        }
        return lines;
    }
}
