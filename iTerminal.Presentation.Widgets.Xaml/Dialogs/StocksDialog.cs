using iConsole.Commands;
using iConsole.Data;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Widgets.Services.Stocks;
using iTerminal.Presentation.Widgets.Xaml.Commands;
using iTerminal.Presentation.Widgets.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Widgets.Xaml.Dialogs;

/// <summary>
/// Tools > Stocks: the watchlist with live quotes. a adds a stock (search, then Enter on a hit), d or Delete removes one after a y/n,
/// r refreshes. Its layout and bindings are in <c>StocksDialog.xaml</c>; the columns, which depend on the width, are set here.
/// </summary>
public sealed partial class StocksDialog : XamlDialog
{
    private int _columnsWidth = -1;

    public StocksDialog(IThemeService themeService, IServiceProvider services)
        : base(UiText.Get("Dialog.Stocks", "Stocks"), themeService)
    {
        ViewModel = new StocksModel(services.GetRequiredService<IStockService>());
        Add = new AddStockCommand(this);
        Remove = new RemoveStockCommand(this, ConsoleKey.D);
        RemoveKey = new RemoveStockCommand(this, ConsoleKey.Delete);
        RefreshQuotes = new RefreshQuotesCommand(this);
        InitializeComponent(services, ViewModel);
        WatchTable.RowForeground = StocksModel.RowColor;
    }

    public StocksModel ViewModel { get; }

    public ICommand Add { get; }

    public ICommand Remove { get; }

    public ICommand RemoveKey { get; }

    public ICommand RefreshQuotes { get; }

    public override void OnInitializeCommands()
    {
        base.OnInitializeCommands();
        AddCommand(Add);
        AddCommand(Remove);
        AddCommand(RemoveKey);
        AddCommand(RefreshQuotes);
    }

    public override async Task OnInitializeAsync()
    {
        await base.OnInitializeAsync();
        ViewModel.Open();
    }

    /// <summary>The bindings have hidden the half of the add flow that is not up once the dialog is shown; the keyboard goes to the other.</summary>
    public override async Task ShowAsync()
    {
        await base.ShowAsync();
        ApplyMode();
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        var width = (int)WatchTable.ViewSize.Width;
        if (width > 0 && width != _columnsWidth)
        {
            _columnsWidth = width;
            ViewModel.Width = width;
            WatchTable.Columns.Clear();
            WatchTable.Columns.AddRange(StocksModel.WatchColumns(width));
            HitTable.Columns.Clear();
            HitTable.Columns.AddRange(StocksModel.HitColumns(width));
        }
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType != KeyPressType.Down)
        {
            return await base.HandleKeyEventAsync(keyEvent);
        }
        // A y/n on the footer takes the next key, whatever it is.
        if (ViewModel.IsConfirming)
        {
            ViewModel.Answer(char.ToLowerInvariant(keyEvent.KeyChar) == 'y');
            return true;
        }
        if (ViewModel.IsAdding)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.Escape:
                    ViewModel.EndAdding();
                    ApplyMode();
                    return true;
                case ConsoleKey.Enter:
                    ViewModel.Submit();
                    return true;
                case ConsoleKey.UpArrow or ConsoleKey.DownArrow or ConsoleKey.PageUp or ConsoleKey.PageDown or ConsoleKey.Home or ConsoleKey.End:
                    // The query box keeps the keyboard, so typing always searches; the hits are driven from here.
                    return await HitTable.HandleKeyEventAsync(keyEvent);
                case ConsoleKey.Tab:
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    /// <summary>a: the add flow, the keyboard in its query box.</summary>
    public void BeginAdding()
    {
        ViewModel.BeginAdding();
        ApplyMode();
    }

    public override void OnIdle()
    {
        base.OnIdle();
        var wasAdding = ViewModel.IsAdding;
        ViewModel.OnIdle();
        if (wasAdding != ViewModel.IsAdding)
        {
            ApplyMode();
        }
    }

    public override void Close()
    {
        ViewModel.Close();
        base.Close();
    }

    /// <summary>Lays the page out for the mode the bindings show, and puts the keyboard there: the query box while adding, the watchlist otherwise.</summary>
    private void ApplyMode()
    {
        OnInitializeLayout();
        if (ViewModel.IsAdding)
        {
            QueryBox.SetFocus();
        }
        else
        {
            WatchTable.SetFocus();
        }
    }
}
