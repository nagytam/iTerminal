using iConsole.Inputs;
using iConsole.Inputs.Posix.Interop;
using iConsole.Inputs.Posix.Jobs;
using iConsole.Jobs;
using Microsoft.Extensions.DependencyInjection;

namespace iConsole.Inputs.Posix.Extensions;

public static class PosixInputExtensions
{
    /// <summary>
    /// Linux and macOS: ANSI/SGR mouse + raw stdin via <see cref="PosixTerminalInputPublisherJob"/> and <see cref="TerminalInputConsumerJob"/>.
    /// Call after <c>AddiConsoleCore</c> from <c>iConsole.Application</c>. Nothing is registered on other platforms.
    /// </summary>
    public static IServiceCollection AddPosixTerminalInput(this IServiceCollection services)
    {
        if (!PosixStdin.IsSupported)
        {
            return services;
        }

        services.AddSingleton<PosixTerminalInputPublisherJob>();
        services.AddSingleton<ITerminalInputSource>(sp => sp.GetRequiredService<PosixTerminalInputPublisherJob>());
        services.AddSingleton<IJob>(sp => sp.GetRequiredService<PosixTerminalInputPublisherJob>());
        services.AddSingleton<IJob, TerminalInputConsumerJob>();
        return services;
    }
}
