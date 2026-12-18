using iConsole.Buffers;
using iConsole.Data;
using iConsole.Display;
using iConsole.Graphics;
using iConsole.Helper;
using iConsole.Layouts;
using iConsole.Localization;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Application.Services.BackgroundStart;
using iTerminal.Presentation.Xaml.Models;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>The About box, with the emblem above the text where the terminal draws pictures. Its layout is in <c>AboutDialog.xaml</c>.</summary>
public sealed partial class AboutDialog : XamlDialog
{
    /// <summary>Rows the emblem takes; the same as the splash.</summary>
    private const int LogoRows = 7;

    /// <summary>The rows of text under the emblem.</summary>
    private const int TextRows = 15;

    private readonly IBackgroundStartService? _backgroundStart;
    private readonly SixelOverlay? _sixelOverlay;
    private string? _logoSixel;
    private int _logoColumns;
    private readonly int _colorWidth;

    public AboutDialog(IThemeService themeService, IServiceProvider services)
        : base(UiText.Get("Menu.About", "About"), themeService)
    {
        _backgroundStart = services.GetService<IBackgroundStartService>();
        _sixelOverlay = services.GetService<SixelOverlay>();
        ViewModel = new AboutModel();
        InitializeComponent(services, ViewModel);
        DetailList.SetItems(ViewModel.Details);
        _colorWidth = 16;
    }

    public AboutModel ViewModel { get; }

    private int FirstRow => _logoSixel is null ? 2 : LogoRows + 1;

    protected override Size? PreferredSize => new Size(80, FirstRow + TextRows + 2);

    public override async Task ShowAsync()
    {
        // Looks for a newer release when About is opened, or as configured.
        _backgroundStart?.Request(BackgroundServices.UpdateCheck);
        await base.ShowAsync();
    }

    public override void Close()
    {
        _sixelOverlay?.Hide(this);
        base.Close();
    }

    public override void OnInitializeLayout()
    {
        if (_logoSixel is null && _sixelOverlay is not null && SplashLogo.TryEncode(TerminalGraphics.Current, LogoRows, out var sixel, out var columns))
        {
            _logoSixel = sixel;
            _logoColumns = columns;
        }
        var width = Math.Max(1, (Parent is null ? (int)ViewSize.Width : Math.Min(80, (int)Parent.ViewSize.Width)) - 2);
        if (Root is iConsole.Controls.StackPanel root)
        {
            root.SetRule(EmblemRows, SizeRule.Fixed(FirstRow - 1));
        }
        foreach (var (label, text) in new[]
        {
            (ProductLine, ViewModel.Product), (MottoLine, ViewModel.Motto), (CopyrightLine, ViewModel.Copyright),
            (TaglineLine, ViewModel.Tagline), (HintLine, ViewModel.Hint), (CloseLine, ViewModel.Close),
        })
        {
            // Each line is centred on its own; one wider than the dialog ends on an ellipsis.
            label.Text = text.Length <= width ? text.Expand(width) : width > 1 ? text[..(width - 1)] + "…" : text.Cut(width);
        }
        ProductLine.ForegroundColor = ThemeService.CurrentColorScheme.SelectedFocusedForeground;
        // The label/value block stands in the middle, as wide as its longest row.
        var details = ViewModel.Details;
        var block = Math.Min(width, details.Max(pair => pair.Key.Length) + 3 + details.Max(pair => pair.Value.Length));
        DetailRow.SetRule(DetailMargin, SizeRule.Fixed(Math.Max(0, (width - block) / 2)));
        ColorRow.SetRule(ColorMargin, SizeRule.Fixed(Math.Max(0, (width - _colorWidth) / 2)));
        base.OnInitializeLayout();
    }

    public override void Draw(IBuffer buffer)
    {
        base.Draw(buffer);
        if (_sixelOverlay is null || _logoSixel is null || ViewSize.Width < 3)
        {
            return;
        }
        var colors = ThemeService.CurrentColorScheme;
        var x = (int)AbsolutePosition.X + 1 + Math.Max(0, ((int)ViewSize.Width - 2 - _logoColumns) / 2);
        var y = (int)AbsolutePosition.Y + 1;
        var blank = new ConxelString(new string(' ', _logoColumns), colors.Foreground, colors.Background);
        for (var row = 0; row < LogoRows; row++)
        {
            buffer.Write(ZOrder, new Position((uint)x, (uint)(y + row)), new Size(_logoColumns, 1), blank);
        }
        _sixelOverlay.Show(this, x, y, _logoColumns, LogoRows, _logoSixel, colors.Background);
    }
}
