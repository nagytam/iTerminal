using iTerminal.Application.Services.Processes;
using iTerminal.Infrastructure.Services.Scanning.Sane;
using iTerminal.Application.Services.Scanning;
using iTerminal.Infrastructure.Services.Scanning.Twain;

namespace iTerminal.Infrastructure.Services.Scanning;

/// <summary>Picks the scanner backend for the platform: TWAIN on Windows, SANE everywhere else.</summary>
public static class ScannerBackends
{
    public static IScannerBackend Create(IExternalProcessRunner processRunner) =>
        OperatingSystem.IsWindows()
            ? new TwainScannerBackend()
            : new SaneScannerBackend(processRunner);
}
