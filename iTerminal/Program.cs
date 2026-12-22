using iTerminal.Presentation.Xaml.Application;
using iConsole.Application;
using Microsoft.Extensions.DependencyInjection;
using iConsole.Desktops;
using iConsole.Inputs.Posix.Extensions;
using iConsole.Inputs.Windows.Extensions;
using iTerminal.Composition;
using iTerminal.Presentation.Widgets.Application;
using iTerminal.Presentation.Widgets.Xaml.Application;
using iTerminal.Presentation.Xaml.Screens;
using iTerminal.Presentation.Xaml.Services;
using iTerminal.Application.DevelopmentStudio.Application;
using iTerminal.Application.DevelopmentStudio.Xaml.Application;

// The XAML build of iTerminal. It starts the same console framework and the same composition as the application (AddiTerminal, the
// widgets and the Development studio), so every service and dialog is registered once, in iTerminal.Composition. Only the screen and
// the two services that belong to the XAML pages are registered here.
var builder = iConsoleApplication.CreateBuilder(args);

builder.Services.AddDefaultConsoleDriver();
builder.Services.AddiConsoleCore();
if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
{
    // Raw stdin and mouse reports: the POSIX input on Linux and macOS.
    builder.Services.AddPosixTerminalInput();
}
else
{
    await builder.Services.AddInputWindowsAsync(builder.Configuration);
}

builder.Services.AddiTerminal(builder.Configuration);
// The assistant's actions and the file paste on the XAML screen, in place of the composition's inert defaults.
builder.Services.AddXamlUi();
builder.Services.AddWidgets(builder.Configuration);
// The widgets as XAML dialogs, on the widgets' own services, offered by the main screen's Tools menu.
builder.Services.AddXamlWidgets();
builder.Services.AddXamlDevelopmentStudio();
builder.Services.AddXamlTools();
builder.Services.AddXamlDialogs();
builder.Services.AddDevelopmentStudio();

// The XAML pages' own services.
builder.Services.AddSingleton<IStartFolder, CurrentDirectoryStartFolder>();
builder.Services.AddSingleton<IDeletePolicy, RecycleBinDeletePolicy>();

builder.UseDesktop<Desktop>();
builder.UseScreen<MainScreen>();

var app = builder.Build();
await using (app)
{
    await app.RunAsync();
}
return 0;
