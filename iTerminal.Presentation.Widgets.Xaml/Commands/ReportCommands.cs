using iConsole.Commands;
using iConsole.Data;
using iTerminal.Presentation.Widgets.Xaml.Models;

namespace iTerminal.Presentation.Widgets.Xaml.Commands;

/// <summary>F5 in a report dialog: builds the report again.</summary>
public sealed class RefreshReportCommand(ReportModel model) : Command
{
    public override string Title => "Refresh";

    public override Key? Key { get; init; } = new(ConsoleKey.F5, false, false, false);

    public override Task ExecuteAsync(object? args)
    {
        model.Refresh();
        return Task.CompletedTask;
    }
}

/// <summary>A in a report dialog with an alarm: switches the alarm on or off.</summary>
public sealed class ToggleAlarmCommand(ReportModel model) : Command
{
    public override string Title => "Switch alarm";

    public override Key? Key { get; init; } = new(ConsoleKey.A, false, false, false);

    public override bool CanExecute() => base.CanExecute() && model.HasAlarm;

    public override Task ExecuteAsync(object? args)
    {
        model.ToggleAlarm();
        return Task.CompletedTask;
    }
}
