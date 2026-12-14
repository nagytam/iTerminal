using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Presentation.Controls;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>
/// Shift+Alt+F1: the local and UTC date and time, the time zone and its offset, and a world map with the zone marked. The text is
/// refreshed on every idle pass, so the clock keeps running. Its layout is in <c>DateTimeDialog.xaml</c>.
/// </summary>
public sealed partial class DateTimeDialog : XamlDialog
{
    private readonly Func<TimeZoneInfo> _zone;

    /// <param name="zone">The zone to show; the system's by default. A test passes a fixed one.</param>
    public DateTimeDialog(IThemeService themeService, IServiceProvider services, Func<TimeZoneInfo>? zone = null)
        : base(DateTimeLines.Title, themeService)
    {
        _zone = zone ?? (() => TimeZoneInfo.Local);
        InitializeComponent(services);
        Body.Lines = Lines();
    }

    protected override Size? PreferredSize => Parent is null ? null : new Size(Math.Min(80, Parent.ViewSize.Width), Math.Min(22, Parent.ViewSize.Height));

    public override void OnIdle()
    {
        Body.Lines = Lines();
        base.OnIdle();
    }

    private IReadOnlyList<InfoLines.Line> Lines() =>
        [.. DateTimeLines.Build(DateTime.UtcNow, _zone()).Select(text => new InfoLines.Line(text))];
}
