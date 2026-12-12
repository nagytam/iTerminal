using iTerminal.Application.DevelopmentStudio.Application;
using iTerminal.Composition;
using iTerminal.Presentation.Screens;
using iTerminal.Infrastructure.Services.Updates;
using iTerminal.Infrastructure.Hosting;
using iTerminal.Application.Services.Updates;
using iTerminal.Application.Services.Elevation;
using iTerminal.Application.Services;
using iTerminal.Application.Hosting;
using iConsole.Application;
using iConsole.Desktops;
using iConsole.Inputs.Posix.Extensions;
using iConsole.Inputs.Windows.Extensions;
using iTerminal.Presentation.Widgets.Application;
using Microsoft.Extensions.DependencyInjection;

// A copy restarted with elevated rights is started while the one it replaces is still shutting down.
// The settings are written back whole when that one exits, so wait for it before touching them.
var launch = LaunchOptions.Parse(args);
if (launch.HelpRequested)
{
    return launch.ShowHelp();
}

foreach (string unknown in launch.UnknownSwitches())
{
    // The interface still starts: an old shortcut or script keeps working, and the warning names the switch that was not understood.
    await Console.Error.WriteLineAsync($"iTerminal: unknown switch '{unknown}' is ignored. Run iTerminal --help for the switches.");
}

if (launch.ParentProcessId is { } parentId)
{
    try
    {
        using var parent = System.Diagnostics.Process.GetProcessById(parentId);
        parent.WaitForExit(TimeSpan.FromSeconds(20));
    }
    catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
    {
        // Already gone.
    }
}

iConsole.Diagnostics.StartupTrace.Mark("main");
// Entity Framework's first use takes over a second; it starts now and runs beside the registrations below.
_ = iTerminal.Infrastructure.Data.DatabaseWarmUp.Start();
var builder = iConsoleApplication.CreateBuilder(args);

builder.Services.AddDefaultConsoleDriver();
builder.Services.AddiConsoleCore();
if (OperatingSystem.IsLinux())
{
    builder.Services.AddLinuxTerminalInput();
}
else
{
    await builder.Services.AddInputWindowsAsync(builder.Configuration);
}

builder.Services.AddiTerminal(builder.Configuration);
builder.Services.AddWidgets(builder.Configuration);
builder.Services.AddDevelopmentStudio();
builder.UseDesktop<Desktop>();
builder.UseScreen<TerminalScreen>();

iConsole.Diagnostics.StartupTrace.Mark("services-registered");
var app = builder.Build();
iConsole.Diagnostics.StartupTrace.Mark("built");

// --update installs the newest release without the interface, and returns so that the installer or update script can replace the files.
// Ctrl+C cancels the check or the download instead of ending the process mid-step; a second Ctrl+C ends it at once.
if (launch.Update)
{
    await using (app)
    {
        using var cancel = new CancellationTokenSource();
        ConsoleCancelEventHandler onCancel = (_, e) =>
        {
            if (cancel.IsCancellationRequested)
            {
                return;
            }

            e.Cancel = true;
            cancel.Cancel();
        };

        Console.CancelKeyPress += onCancel;
        try
        {
            return await UpdateCommandLine.RunAsync(app.Services.GetRequiredService<IUpdateService>(), Console.Out, cancel.Token, UpdateCommandLine.ConsoleBarColumns());
        }
        finally
        {
            Console.CancelKeyPress -= onCancel;
        }
    }
}

// The saved passwords open with the key the app generated for them, before any panel restores a remote folder.
app.Services.GetRequiredService<IPasswordManager>().Unlock();

// After the unlock: a service built before it (the AI client reads its key from the store) would be built without its secret.
iTerminal.Presentation.Hosting.StartupWarmUp.Start(app.Services);

var elevation = app.Services.GetRequiredService<IElevationService>();
if (elevation.IsElevated)
{
    try
    {
        Console.Title = $"{ApplicationInfo.Title} (administrator)";
    }
    catch (IOException)
    {
        // No console title to set.
    }

    app.Services.GetService<iConsole.Services.INotificationService>()?.Notify(
        "Running as administrator",
        "Everything started from here has full rights.",
        iConsole.Services.NotificationSeverity.Warning);
}

iConsole.Diagnostics.StartupTrace.Mark("run");
// Disposed before the relaunch below: an exec replaces the process and would skip the dispose.
await using (app)
{
    await app.RunAsync();
}

// Restarting as root on Unix replaces this process once the host has stopped and given the terminal back.
PendingRelaunch.TryExecute();
return 0;
