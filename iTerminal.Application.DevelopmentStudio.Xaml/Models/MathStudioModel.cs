using iTerminal.Application.DevelopmentStudio.Workloads.Math.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Math.Services;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Application.DevelopmentStudio.Xaml.Models;

/// <summary>One line of the math transcript: an input, a result, a line of a plot, or an error.</summary>
public sealed record MathLine(string Text, bool IsError)
{
    public override string ToString() => Text;
}

/// <summary>
/// The Math studio: a read-eval-print loop over a <see cref="MathSession"/>. The session is a singleton, so its names and the
/// transcript survive closing the dialog, as the SQL history does. Up and Down recall the earlier inputs.
/// </summary>
public sealed class MathStudioModel : ObservableModel
{
    public const string Footer = "Enter evaluate  Up/Down earlier inputs  Esc close";

    private readonly MathSession _session;
    private readonly List<MathLine> _transcript = [];
    private readonly List<string> _history = [];
    private int _historyPosition;
    private IReadOnlyList<MathLine> _lines = [];
    private string _input = string.Empty;
    private MathDialect _dialect;
    private string _status = string.Empty;

    public MathStudioModel(MathSession session)
    {
        _session = session;
        _dialect = session.Dialect;
        RefreshStatus();
    }

    public static IReadOnlyList<MathDialect> Dialects { get; } = Enum.GetValues<MathDialect>();

    /// <summary>The syntax the session reads and prints. Changing it keeps the names the session has.</summary>
    public MathDialect Dialect
    {
        get => _dialect;
        set
        {
            Set(ref _dialect, value);
            _session.Dialect = value;
            RefreshStatus();
        }
    }

    public IReadOnlyList<MathLine> Lines { get => _lines; private set => Set(ref _lines, value); }

    public string Input { get => _input; set => Set(ref _input, value); }

    public string Status { get => _status; private set => Set(ref _status, value); }

    /// <summary>Evaluates one input and appends its echo and its output to the transcript.</summary>
    public void Execute(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;

        _history.Add(text);
        _historyPosition = _history.Count;
        string prompt = Dialect == MathDialect.Octave ? ">> " : "In:= ";
        _transcript.Add(new MathLine(prompt + text, IsError: false));
        foreach (MathOutput output in _session.Execute(text))
        {
            foreach (string line in output.Text.Split('\n'))
            {
                _transcript.Add(new MathLine(line, output.Kind == MathOutputKind.Error));
            }
        }

        Lines = [.. _transcript];
        Input = string.Empty;
        RefreshStatus();
    }

    /// <summary>Puts the previous input in the input line.</summary>
    public void PreviousInput()
    {
        if (_historyPosition == 0) return;
        _historyPosition--;
        Input = _history[_historyPosition];
    }

    /// <summary>Puts the next input in the input line, or an empty line after the last.</summary>
    public void NextInput()
    {
        if (_historyPosition >= _history.Count) return;
        _historyPosition++;
        Input = _historyPosition < _history.Count ? _history[_historyPosition] : string.Empty;
    }

    /// <summary>Forgets the names and the transcript.</summary>
    public void Clear()
    {
        _session.Clear();
        _transcript.Clear();
        _history.Clear();
        _historyPosition = 0;
        Lines = [];
        RefreshStatus();
    }

    private void RefreshStatus()
    {
        Status = $"{Dialect} syntax   {_session.Values.Count} names defined";
    }
}
