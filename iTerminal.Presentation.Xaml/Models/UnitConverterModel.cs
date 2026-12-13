using iConsole.Commands;
using iConsole.Data;
using iTerminal.Presentation.Model.UnitConverter;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A category of the unit converter's list.</summary>
public sealed record CategoryRow(UnitCategory Category)
{
    public override string ToString() => UnitCatalog.GetCategoryName(Category);
}

/// <summary>A unit of the From and To lists: its place in the category, its name and its symbol.</summary>
public sealed record UnitRow(int Index, UnitDefinition Unit)
{
    public override string ToString() => $"{Unit.Name} ({Unit.Symbol})";
}

/// <summary>
/// Tools > Unit Converter over the original's <see cref="UnitConverterEngine"/>: the category, the two units and the value, each bound to a
/// control of <c>UnitConverterDialog.xaml</c>, and the result worked out again whenever one of them changes.
/// </summary>
public sealed class UnitConverterModel : ObservableModel
{
    private readonly UnitConverterEngine _engine = new();
    private CategoryRow _category;
    private IReadOnlyList<UnitRow> _units = [];
    private UnitRow? _from;
    private UnitRow? _to;

    public UnitConverterModel()
    {
        Categories = [.. Enum.GetValues<UnitCategory>().Select(category => new CategoryRow(category))];
        _category = Categories.First(row => row.Category == _engine.Category);
        LoadUnits();
        Swap = new SwapUnitsCommand(this);
    }

    public IReadOnlyList<CategoryRow> Categories { get; }

    public CategoryRow CurrentCategory
    {
        get => _category;
        set
        {
            if (value is not null && Set(ref _category, value))
            {
                _engine.SetCategory(value.Category);
                LoadUnits();
                Changed();
            }
        }
    }

    public IReadOnlyList<UnitRow> Units
    {
        get => _units;
        private set => Set(ref _units, value);
    }

    public UnitRow? FromUnit
    {
        get => _from;
        set
        {
            if (value is not null && Set(ref _from, value))
            {
                _engine.SetFromUnit(value.Index);
                Changed();
            }
        }
    }

    public UnitRow? ToUnit
    {
        get => _to;
        set
        {
            if (value is not null && Set(ref _to, value))
            {
                _engine.SetToUnit(value.Index);
                Changed();
            }
        }
    }

    /// <summary>The value typed, in the From unit; bound two ways to the value box.</summary>
    public string Value
    {
        get => _engine.InputText;
        set
        {
            if (value != _engine.InputText)
            {
                _engine.SetInputText(value ?? string.Empty);
                Changed();
            }
        }
    }

    public string Heading => $"Unit Converter — {UnitCatalog.GetCategoryName(_engine.Category)}";

    /// <summary>The conversion, or why there is none: an empty value, or one that is not a number.</summary>
    public string Result
    {
        get
        {
            var from = _engine.Units[_engine.FromUnitIndex];
            var to = _engine.Units[_engine.ToUnitIndex];
            if (string.IsNullOrEmpty(_engine.ResultText))
            {
                return string.IsNullOrWhiteSpace(_engine.InputText)
                    ? $"Type a value in {from.Name} to convert it to {to.Name}."
                    : $"\"{_engine.InputText}\" is not a number.";
            }
            return $"{_engine.InputText} {from.Symbol}  =  {_engine.ResultText} {to.Symbol}";
        }
    }

    public static string Footer => "Tab next  Up/Down choose  F6 swap  Esc close";

    /// <summary>F6: the From and To units change places.</summary>
    public ICommand Swap { get; }

    public void SwapUnits()
    {
        _engine.SwapUnits();
        _from = _units[_engine.FromUnitIndex];
        _to = _units[_engine.ToUnitIndex];
        OnPropertyChanged(nameof(FromUnit));
        OnPropertyChanged(nameof(ToUnit));
        Changed();
    }

    private void LoadUnits()
    {
        Units = [.. _engine.Units.Select((unit, index) => new UnitRow(index, unit))];
        _from = _units[_engine.FromUnitIndex];
        _to = _units[_engine.ToUnitIndex];
        OnPropertyChanged(nameof(FromUnit));
        OnPropertyChanged(nameof(ToUnit));
    }

    private void Changed()
    {
        OnPropertyChanged(nameof(Result));
        OnPropertyChanged(nameof(Heading));
    }

    private sealed class SwapUnitsCommand(UnitConverterModel model) : Command
    {
        public override string Title => "Swap";

        public override Key? Key { get; init; } = new(ConsoleKey.F6, false, false, false);

        public override Task ExecuteAsync(object? args)
        {
            model.SwapUnits();
            return Task.CompletedTask;
        }
    }
}
