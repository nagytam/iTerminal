using iConsole.Commands;
using iTerminal.Presentation.Model.Calculator;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>
/// The calculator: the shared <see cref="CalculatorEngine"/> of the original, its three modes, and a command per key of the keypad, which
/// the buttons of <c>CalculatorDialog.xaml</c> bind to. A key a mode or a numeral base does not take cannot run (8 in binary, A outside
/// hexadecimal), so its button is greyed out.
/// </summary>
public sealed class CalculatorModel : ObservableModel
{
    private readonly CalculatorEngine _engine = new();

    public CalculatorModel()
    {
        Seven = Key("7", () => E.InputDigit('7'), () => Dig(7));
        Eight = Key("8", () => E.InputDigit('8'), () => Dig(8));
        Nine = Key("9", () => E.InputDigit('9'), () => Dig(9));
        Divide = Key("/", () => E.ApplyOperator("/"));
        ClearEntry = Key("CE", () => E.ClearEntry());
        Four = Key("4", () => E.InputDigit('4'), () => Dig(4));
        Five = Key("5", () => E.InputDigit('5'), () => Dig(5));
        Six = Key("6", () => E.InputDigit('6'), () => Dig(6));
        Multiply = Key("*", () => E.ApplyOperator("*"));
        ClearAll = Key("C", () => E.Clear());
        One = Key("1", () => E.InputDigit('1'));
        Two = Key("2", () => E.InputDigit('2'), () => Dig(2));
        Three = Key("3", () => E.InputDigit('3'), () => Dig(3));
        Subtract = Key("-", () => E.ApplyOperator("-"));
        Negate = Key("±", () => E.ToggleSign());
        Zero = Key("0", () => E.InputDigit('0'));
        Point = Key(".", () => E.InputDecimalPoint(), () => !IsProgramming);
        PercentKey = Key("%", () => E.Percent());
        Add = Key("+", () => E.ApplyOperator("+"));
        Equals = Key("=", () => E.Evaluate());
        Sin = Key("sin", () => E.ApplyUnary("sin"));
        Cos = Key("cos", () => E.ApplyUnary("cos"));
        Tan = Key("tan", () => E.ApplyUnary("tan"));
        Sqrt = Key("√", () => E.ApplyUnary("sqrt"));
        Square = Key("x²", () => E.ApplyUnary("sqr"));
        Ln = Key("ln", () => E.ApplyUnary("ln"));
        Log = Key("log", () => E.ApplyUnary("log"));
        Inverse = Key("1/x", () => E.ApplyUnary("inv"));
        Factorial = Key("n!", () => E.ApplyUnary("fact"));
        Pi = Key("π", () => E.InputConstant("pi"));
        MemoryClear = Key("MC", () => E.MemoryClear());
        MemoryRecall = Key("MR", () => E.MemoryRecall());
        MemoryAdd = Key("M+", () => E.MemoryAdd());
        MemorySubtract = Key("M-", () => E.MemorySubtract());
        MemoryStore = Key("MS", () => E.MemoryStore());
        Binary = Key("BIN", () => E.SetNumeralBase(NumeralBase.Binary));
        Octal = Key("OCT", () => E.SetNumeralBase(NumeralBase.Octal));
        DecimalBase = Key("DEC", () => E.SetNumeralBase(NumeralBase.Decimal));
        Hexadecimal = Key("HEX", () => E.SetNumeralBase(NumeralBase.Hexadecimal));
        Not = Key("NOT", () => E.ApplyUnary("not"));
        And = Key("AND", () => E.ApplyOperator("and"));
        Or = Key("OR", () => E.ApplyOperator("or"));
        Xor = Key("XOR", () => E.ApplyOperator("xor"));
        ShiftLeft = Key("<<", () => E.ApplyOperator("shl"));
        ShiftRight = Key(">>", () => E.ApplyOperator("shr"));
        HexA = Key("A", () => E.InputDigit('A'), () => IsHex);
        HexB = Key("B", () => E.InputDigit('B'), () => IsHex);
        HexC = Key("C", () => E.InputDigit('C'), () => IsHex);
        HexD = Key("D", () => E.InputDigit('D'), () => IsHex);
        HexE = Key("E", () => E.InputDigit('E'), () => IsHex);
        HexF = Key("F", () => E.InputDigit('F'), () => IsHex);
        Modulo = Key("MOD", () => E.ApplyOperator("mod"));
    }

    /// <summary>The width the display is right-aligned to; set by the dialog.</summary>
    public int Width { get; set; } = 40;

    public CalculatorMode Mode => _engine.Mode;

    public bool IsScientific => _engine.Mode == CalculatorMode.Scientific;

    public bool IsProgramming => _engine.Mode == CalculatorMode.Programming;

    /// <summary>The modes, the current one in brackets.</summary>
    public string ModeLine => string.Join("  ", Enum.GetValues<CalculatorMode>().Select(mode => mode == _engine.Mode ? $"[{mode}]" : $" {mode} "))
        + (IsProgramming ? $"   base: {_engine.NumeralBase}" : string.Empty);

    /// <summary>The memory flag and the expression so far.</summary>
    public string Expression => (_engine.Memory != 0 ? "M  " : string.Empty) + _engine.Expression;

    /// <summary>The number shown, right-aligned.</summary>
    public string Display => _engine.Display.PadLeft(Math.Max(1, Width));

    public bool IsError => _engine.IsError;

    public static string Footer => "0-9 . + - * / ^ %  Enter =  Bksp back  Del clear  Space press  Ctrl+←/→ mode  Esc close";

    public ICommand Seven { get; }

    public ICommand Eight { get; }

    public ICommand Nine { get; }

    public ICommand Divide { get; }

    public ICommand ClearEntry { get; }

    public ICommand Four { get; }

    public ICommand Five { get; }

    public ICommand Six { get; }

    public ICommand Multiply { get; }

    public ICommand ClearAll { get; }

    public ICommand One { get; }

    public ICommand Two { get; }

    public ICommand Three { get; }

    public ICommand Subtract { get; }

    public ICommand Negate { get; }

    public ICommand Zero { get; }

    public ICommand Point { get; }

    public ICommand PercentKey { get; }

    public ICommand Add { get; }

    public ICommand Equals { get; }

    public ICommand Sin { get; }

    public ICommand Cos { get; }

    public ICommand Tan { get; }

    public ICommand Sqrt { get; }

    public ICommand Square { get; }

    public ICommand Ln { get; }

    public ICommand Log { get; }

    public ICommand Inverse { get; }

    public ICommand Factorial { get; }

    public ICommand Pi { get; }

    public ICommand MemoryClear { get; }

    public ICommand MemoryRecall { get; }

    public ICommand MemoryAdd { get; }

    public ICommand MemorySubtract { get; }

    public ICommand MemoryStore { get; }

    public ICommand Binary { get; }

    public ICommand Octal { get; }

    public ICommand DecimalBase { get; }

    public ICommand Hexadecimal { get; }

    public ICommand Not { get; }

    public ICommand And { get; }

    public ICommand Or { get; }

    public ICommand Xor { get; }

    public ICommand ShiftLeft { get; }

    public ICommand ShiftRight { get; }

    public ICommand HexA { get; }

    public ICommand HexB { get; }

    public ICommand HexC { get; }

    public ICommand HexD { get; }

    public ICommand HexE { get; }

    public ICommand HexF { get; }

    public ICommand Modulo { get; }

    /// <summary>A typed key: a digit (a hex digit in hexadecimal), an operator, = or Enter, Backspace, Delete or c. False for any other.</summary>
    public bool Type(char character, ConsoleKey key)
    {
        var handled = true;
        var upper = char.ToUpperInvariant(character);
        if (IsHex && upper is >= 'A' and <= 'F')
        {
            _engine.InputDigit(upper);
        }
        else if (character is >= '0' and <= '9')
        {
            _engine.InputDigit(character);
        }
        else if (key == ConsoleKey.Enter || character == '=')
        {
            _engine.Evaluate();
        }
        else if (key == ConsoleKey.Backspace)
        {
            _engine.Backspace();
        }
        else if (key == ConsoleKey.Delete || character is 'c' or 'C')
        {
            _engine.Clear();
        }
        else
        {
            handled = character switch
            {
                '.' when !IsProgramming => Run(_engine.InputDecimalPoint),
                '+' => Run(() => _engine.ApplyOperator("+")),
                '-' => Run(() => _engine.ApplyOperator("-")),
                '*' => Run(() => _engine.ApplyOperator("*")),
                '/' => Run(() => _engine.ApplyOperator("/")),
                '^' => Run(() => _engine.ApplyOperator("pow")),
                '%' => Run(_engine.Percent),
                _ => false,
            };
        }
        if (handled)
        {
            Changed();
        }
        return handled;
    }

    /// <summary>Ctrl+→ and Ctrl+←: the next or the previous mode.</summary>
    public void CycleMode(int delta)
    {
        var modes = Enum.GetValues<CalculatorMode>();
        _engine.SetMode(modes[(Array.IndexOf(modes, _engine.Mode) + delta + modes.Length) % modes.Length]);
        Changed();
    }

    /// <summary>Every shown value is read again, after a key or a mode change.</summary>
    public void Changed() => OnPropertyChanged(string.Empty);

    private CalculatorEngine E => _engine;

    private bool IsHex => IsProgramming && _engine.NumeralBase == NumeralBase.Hexadecimal;

    /// <summary>A decimal digit the numeral base takes: 2 to 7 not in binary, 8 and 9 only in decimal and hexadecimal.</summary>
    private bool Dig(int digit) => !IsProgramming || _engine.NumeralBase switch
    {
        NumeralBase.Binary => digit < 2,
        NumeralBase.Octal => digit < 8,
        _ => true,
    };

    private static bool Run(Action action)
    {
        action();
        return true;
    }

    private ICommand Key(string title, Action action, Func<bool>? canExecute = null) => new CalculatorKey(title, () =>
    {
        action();
        Changed();
    }, canExecute);

    /// <summary>A key of the keypad: what its button shows, does, and whether it can run now.</summary>
    private sealed class CalculatorKey(string title, Action action, Func<bool>? canExecute) : Command
    {
        public override string Title => title;

        public override bool CanExecute() => base.CanExecute() && (canExecute?.Invoke() ?? true);

        public override Task ExecuteAsync(object? args)
        {
            action();
            return Task.CompletedTask;
        }
    }
}
