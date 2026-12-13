using iConsole.Services;
using iTerminal.Application.Games;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// One game of the Games menu. Arrows move, Enter plays, N starts over (asking while a game is on), U takes a move back, M switches
/// between the computer and a second player. The computer thinks on its own task; a move planned for a position that has since changed
/// is dropped.
/// </summary>
public sealed class GameModel : ObservableModel, IDisposable
{
    public const string Footer = "Arrows move  Enter play  N new  U undo  M opponent  Esc close";

    private readonly IGame _game;
    private readonly ITimeProvider _time;
    private IReadOnlyList<GameCell[]> _cells = [];
    private string _status = string.Empty;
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

    public string Heading => $"{_game.Name} — {_game.ModeLabel ?? (!_game.OffersComputerOpponent ? "one player" : _game.VsComputer ? "against the computer" : "two players")}";

    public IReadOnlyList<GameCell[]> Cells
    {
        get => _cells;
        private set
        {
            _cells = value;
            OnPropertyChanged(nameof(Cells));
        }
    }

    public string Status { get => _status; private set => Set(ref _status, value); }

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
        OnPropertyChanged(nameof(Heading));
        Status = _asking ? "A game is on. Start a new one and lose this one? (y/n)"
            : _game.Status + (_thinking is null ? string.Empty : " The computer is thinking…");
    }
}
