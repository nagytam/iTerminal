using iConsole.Localization;
using iConsole.Services;
using iTerminal.Application.Games;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// One game of the Games menu. Arrows move, Enter plays, N starts over (asking while a game is on), U takes a move back, M switches
/// between the computer and a second player. The computer thinks on its own task; a move planned for a position that has since changed
/// is dropped. The model lives as long as its window; the game it shows outlives it, so a game goes on where it was left.
/// </summary>
public sealed class GameModel : ObservableModel, IDisposable
{
    private const int PanelWidth = 28;

    private readonly IGame _game;
    private readonly ITimeProvider _time;
    private IReadOnlyList<GameCell[]> _cells = [];
    private IReadOnlyList<string> _panel = [];
    private long _last;
    private bool _asking;
    private bool _stuck;
    private CancellationTokenSource? _cancellation;
    private Task<Action?>? _thinking;

    public GameModel(IGame game, ITimeProvider time)
    {
        _game = game;
        _time = time;
        _last = time.MonotonicMilliseconds;
        Show();
    }

    /// <summary>Beside the board: the game, its opponent, how it stands, the keys and the rules.</summary>
    public IReadOnlyList<string> Panel
    {
        get => _panel;
        private set
        {
            _panel = value;
            OnPropertyChanged(nameof(Panel));
        }
    }

    public IReadOnlyList<GameCell[]> Cells
    {
        get => _cells;
        private set
        {
            _cells = value;
            OnPropertyChanged(nameof(Cells));
        }
    }

    /// <summary>True while the question whether to give up the game in progress is up.</summary>
    public bool IsAsking => _asking;

    /// <summary>The keys the game on screen answers to, for the help page.</summary>
    public IEnumerable<(string Key, string Description)> KeyHints
    {
        get
        {
            yield return ("Arrows", UiText.Get("Hint.MoveCursor", "Move the cursor"));
            yield return ("Enter", _game.ActivateHint);
            yield return ("Space", UiText.Get("DialogHint.SameAsEnter", "Same as Enter"));
            yield return ("N", UiText.Get("DialogHint.StartGameAgain", "Start the game again"));
            if (_game.OffersUndo)
            {
                yield return ("U", UiText.Get("DialogHint.TakeBackMove", "Take back the last move"));
            }
            if (_game.OffersComputerOpponent)
            {
                yield return ("M", UiText.Get("DialogHint.SwitchComputerTwoPlayers", "Switch between the computer and two players"));
            }
            foreach (var key in _game.ExtraKeys)
            {
                yield return key;
            }
        }
    }

    /// <summary>Takes the question down and keeps the game.</summary>
    public void KeepGame()
    {
        _asking = false;
        Show();
    }

    public void Move(int x, int y)
    {
        _asking = false;
        _game.MoveCursor(x, y);
        Show();
    }

    public void Activate()
    {
        _asking = false;
        _stuck = false;
        _game.Activate();
        Show();
    }

    /// <summary>A typed character; false when neither the game nor the page has a use for it.</summary>
    public bool Type(char key)
    {
        if (_asking)
        {
            _asking = false;
            if (char.ToLowerInvariant(key) == 'y')
            {
                StartOver();
            }
            Show();
            if (char.ToLowerInvariant(key) is 'y' or 'n')
            {
                return true;
            }
        }
        if (_game.TryChar(key))
        {
            _stuck = false;
            Show();
            return true;
        }
        switch (char.ToLowerInvariant(key))
        {
            case 'n':
                if (_game.InProgress)
                {
                    // Snake and Tetris keep moving while the question is up, so they stop first.
                    _game.Pause();
                    _asking = true;
                    Show();
                }
                else
                {
                    StartOver();
                }
                return true;
            case 'u' when _game.OffersUndo:
                Cancel();
                _stuck = false;
                _game.Undo();
                Show();
                return true;
            case 'm' when _game.OffersComputerOpponent:
                Cancel();
                _stuck = false;
                _game.VsComputer = !_game.VsComputer;
                Show();
                return true;
            default:
                return false;
        }
    }

    public void Tick()
    {
        var now = _time.MonotonicMilliseconds;
        var passed = TimeSpan.FromMilliseconds(Math.Min(now - _last, 1000));
        _last = now;
        var changed = _game.Tick(passed);
        if (_thinking is { IsCompleted: true } done)
        {
            _thinking = null;
            if (done.IsCompletedSuccessfully && done.Result is { } move)
            {
                move();
            }
            else
            {
                _stuck = true;
            }
            changed = true;
        }
        if (_thinking is null && !_stuck && _game.IsComputerTurn)
        {
            if (_game.PlanComputerMove() is { } plan)
            {
                _cancellation?.Dispose();
                _cancellation = new CancellationTokenSource();
                var token = _cancellation.Token;
                _thinking = Task.Run(() => plan(token), token);
                changed = true;
            }
        }
        if (_asking && !_game.InProgress)
        {
            // The game ended while the question was up: there is nothing left to lose.
            _asking = false;
            changed = true;
        }
        if (changed)
        {
            Show();
        }
    }

    public void Dispose()
    {
        _game.Pause();
        Cancel();
    }

    private void StartOver()
    {
        Cancel();
        _stuck = false;
        _game.NewGame();
        Show();
    }

    private void Cancel()
    {
        _cancellation?.Cancel();
        _cancellation?.Dispose();
        _cancellation = null;
        _thinking = null;
    }

    private void Show()
    {
        Cells = _game.Render();
        var mode = _game.ModeLabel ?? Mode();
        List<string> panel = [_game.Name, mode, string.Empty];
        if (_asking)
        {
            panel.AddRange(Wrap(UiText.Get("Games.ConfirmNew", "A game is on. Start a new one and lose this one? (y/n)")));
        }
        else
        {
            panel.AddRange(Wrap(_thinking is null ? _game.Status : $"{_game.Status} {UiText.Get("Games.Thinking", "The computer is thinking…")}"));
        }
        panel.Add(string.Empty);
        panel.AddRange(Hints());
        panel.AddRange(_game.ExtraKeys.SelectMany(key => Wrap($"{key.Key}: {key.Description}")));
        panel.Add(string.Empty);
        panel.AddRange(Wrap(_game.Rules));
        Panel = panel;
    }

    private string Mode()
    {
        if (!_game.OffersComputerOpponent)
        {
            return UiText.Get("Games.OnePlayer", "one player");
        }
        return _game.VsComputer
            ? UiText.Get("Games.Mode.VsComputer", "against the computer")
            : UiText.Get("Games.Mode.TwoPlayers", "two players");
    }

    /// <summary>The short key list, only with the keys this game answers to.</summary>
    private IEnumerable<string> Hints()
    {
        List<string> hints =
        [
            UiText.Get("Games.HintMove", "Arrows:move"),
            string.Format(UiText.Get("Games.HintEnter", "Enter:{0}"), _game.ActivateLabel),
            UiText.Get("Games.HintNew", "N:new"),
        ];
        if (_game.OffersUndo)
        {
            hints.Add(UiText.Get("Games.HintUndo", "U:undo"));
        }
        if (_game.OffersComputerOpponent)
        {
            hints.Add(UiText.Get("Games.HintMode", "M:mode"));
        }
        hints.Add(UiText.Get("Hint.Part.EscClose", "Esc:close"));

        // Two spaces between hints, and a hint is never split across lines.
        var line = string.Empty;
        foreach (var hint in hints)
        {
            if (line.Length > 0 && line.Length + 2 + hint.Length > PanelWidth)
            {
                yield return line;
                line = string.Empty;
            }
            line = line.Length == 0 ? hint : $"{line}  {hint}";
        }
        yield return line;
    }

    private static IEnumerable<string> Wrap(string text)
    {
        var line = string.Empty;
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.Length > 0 && line.Length + 1 + word.Length > PanelWidth)
            {
                yield return line;
                line = string.Empty;
            }
            line = line.Length == 0 ? word : $"{line} {word}";
        }
        if (line.Length > 0)
        {
            yield return line;
        }
    }
}
