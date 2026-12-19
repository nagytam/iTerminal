using iConsole.Desktops;
using iTerminal.Presentation.Xaml.Screens;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Application;

/// <summary>The services that act on the main screen (the assistant, the paste) find it on the desktop through here.</summary>
internal static class MainScreenLocator
{
    /// <summary>The main screen of the desktop, or null while none is up.</summary>
    internal static MainScreen? Find(IServiceProvider services) =>
        services.GetRequiredService<IDesktop>().Screens.OfType<MainScreen>().FirstOrDefault();
}
