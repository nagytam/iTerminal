using System.Linq;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.IO;
using iConsole.Interfaces;
using iTerminal.Application.Services.KeyBindings;
using iTerminal.Application.Services;
using iTerminal.Composition;
using iTerminal.Presentation.Widgets.Application;

namespace iTerminal.Test;

/// <summary>
/// The sandbox the end-to-end suite and the XAML application's suite share: <see cref="AddSandbox"/> replaces every service that
/// would reach outside the test machine with the <see cref="SandboxServices"/> stand-ins, and <see cref="PutInRecycleBin"/> writes
/// an item into the sandbox's own recycle bin.
/// </summary>
public static class TerminalApp
{
    /// <summary>
    /// Puts a file in the sandbox's recycle bin as if it had been deleted from
    /// <paramref name="originalPath"/> at <paramref name="deleted"/>: the content and the record
    /// beside it, as Windows writes them. <paramref name="content"/> null makes it a deleted folder.
    /// </summary>
    public static void PutInRecycleBin(string binFolder, string id, string originalPath, string? content, DateTime deleted)
    {
        Directory.CreateDirectory(binFolder);
        var extension = Path.GetExtension(originalPath);
        var contentPath = Path.Combine(binFolder, "$R" + id + extension);
        if (content is null)
        {
            Directory.CreateDirectory(contentPath);
            File.WriteAllText(Path.Combine(contentPath, "inside.txt"), "inside the deleted folder");
        }
        else
        {
            File.WriteAllText(contentPath, content);
        }

        File.WriteAllBytes(
            Path.Combine(binFolder, "$I" + id + extension),
            iTerminal.Application.Services.Recycle.WindowsRecycleBinStore.BuildRecord(originalPath, content?.Length ?? 0, deleted));
    }

    /// <summary>
    /// Replaces every service that would reach outside the sandbox: the network, the machine's devices, shells, clipboards, recycle bins
    /// and the real logger. <paramref name="root"/> is the sandbox folder: path completion lists only below it, and the sandbox's own
    /// recycle bin and Trash live in it. Called after the application's own registrations. The end-to-end suite of the XAML application
    /// uses it, so it cannot reach outside the sandbox.
    /// </summary>
    public static void AddSandbox(IServiceCollection services, string root)
    {
        // The production logger writes iTerminal.log into the working directory.
        services.AddSingleton<Serilog.ILogger>(Serilog.Core.Logger.None);
        // The macOS notice about Option as Meta would cover the screen a few seconds into every run; the tests drive the keys themselves.
        foreach (var hint in services.Where(d => d.ServiceType == typeof(iConsole.Jobs.IJob) && d.ImplementationType == typeof(iTerminal.Presentation.Jobs.OptionMetaHintJob)).ToList())
        {
            services.Remove(hint);
        }
        // The terminal's progress sequence never reaches the developer's own terminal during a run.
        services.AddSingleton<iConsole.Services.ITerminalProgressService, SandboxServices.TerminalProgress>();

        // Path completion lists only the sandbox's own folders, never the machine's.
        services.AddSingleton<IDirectoryLister>(new SandboxServices.DirectoryLister(root));

        // Nothing reaches outside the machine: no network scan, no WinGet, no quote server.
        services.AddSingleton<INetworkDiscoveryService, SandboxServices.NetworkDiscovery>();
        services.AddSingleton<iTerminal.Application.Services.PackageManager.IPackageManagerService, SandboxServices.PackageManager>();
        services.AddSingleton<iTerminal.Application.Services.RuntimeDependencies.IRuntimeDependencyService, SandboxServices.Dependencies>();
        // llama.cpp: no server is started, no build is downloaded, and no model is fetched (see SandboxServices).
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions
            .RemoveAll<iTerminal.Application.AI.ILlamaCppServer>(services);
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions
            .RemoveAll<iTerminal.Application.Services.RuntimeDependencies.ILlamaCppRuntimeDependency>(services);
        // The real model source is taken out: it would download and delete files. The sandbox source has the same name.
        foreach (ServiceDescriptor descriptor in services
            .Where(d => d.ServiceType == typeof(iTerminal.Application.AI.IAiModelSource) && d.ImplementationType == typeof(iTerminal.Infrastructure.AI.LlamaCppModelSource))
            .ToList())
        {
            services.Remove(descriptor);
        }
        services.AddSingleton<iTerminal.Application.AI.IAiModelSource, SandboxServices.LlamaCppModels>();
        // MCP servers: no program is started and nothing is sent.
        services.AddSingleton<iTerminal.Application.AI.IAiMcpConnector, SandboxServices.McpServers>();
        // Ollama and MLX run through TNagy.AIRuntime, which would install and start their servers on this machine: the real
        // model sources, their servers and their start-up jobs are taken out, and each source is replaced by one that is never reachable.
        foreach (ServiceDescriptor descriptor in services
            .Where(d => d.ServiceType == typeof(iTerminal.Application.AI.IAiModelSource)
                && (d.ImplementationType == typeof(iTerminal.Infrastructure.AI.OllamaModelSource) || d.ImplementationType == typeof(iTerminal.Infrastructure.AI.MlxModelSource)))
            .ToList())
        {
            services.Remove(descriptor);
        }
        foreach (ServiceDescriptor descriptor in services
            .Where(d => d.ServiceType == typeof(iConsole.Jobs.IJob) && (d.ImplementationType == typeof(iTerminal.Presentation.Jobs.OllamaServerJob) || d.ImplementationType == typeof(iTerminal.Presentation.Jobs.MlxServerJob)))
            .ToList())
        {
            services.Remove(descriptor);
        }
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions
            .RemoveAll<iTerminal.Application.AI.IOllamaAiServer>(services);
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions
            .RemoveAll<iTerminal.Application.AI.IMlxAiServer>(services);
        services.AddSingleton<iTerminal.Application.AI.IAiModelSource>(_ => new SandboxServices.UnreachableLocalModels(iTerminal.Application.AI.LocalAiSources.Ollama, iTerminal.Application.AI.AiProvider.Ollama, "http://127.0.0.1:11434", "http://127.0.0.1:11434/v1/"));
        services.AddSingleton<iTerminal.Application.AI.IAiModelSource>(_ => new SandboxServices.UnreachableLocalModels(iTerminal.Application.AI.LocalAiSources.Mlx, iTerminal.Application.AI.AiProvider.OpenAI, iTerminal.Application.AI.LocalAiSources.MlxAddress, iTerminal.Application.AI.LocalAiSources.MlxBaseUrlWithVersion));
        services.AddSingleton<iTerminal.Application.AI.ILlamaCppServer, SandboxServices.LlamaCppServer>();
        // The AI model dialog's install: no provider is downloaded or started (see SandboxServices).
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions
            .RemoveAll<iTerminal.Application.AI.IAiProviderInstaller>(services);
        services.AddSingleton<iTerminal.Application.AI.IAiProviderInstaller, SandboxServices.AiProviderInstaller>();
        services.AddSingleton<iTerminal.Application.Services.RuntimeDependencies.ILlamaCppRuntimeDependency, SandboxServices.LlamaCppRuntime>();
        services.AddSingleton<iTerminal.Application.Services.Sdk.ISdkManager, SandboxServices.Sdks>();
        services.AddSingleton<Presentation.Widgets.Services.Stocks.IStockQuoteProvider, SandboxServices.StockQuotes>();
        // Evidence entries are time-stamped by no authority: no request leaves the sandbox.
        services.AddSingleton<iTerminal.Application.Services.Timestamps.ITimestampAuthority, SandboxServices.TimestampAuthority>();
        services.AddSingleton<iTerminal.Application.Services.NetworkTime.INetworkTimeService, SandboxServices.NetworkTime>();
        // Voice input records from no microphone and recognises with no model: the real service runs on stand-ins.
        services.AddSingleton<iTerminal.Application.Media.Speech.ISpeechRecognizer, SandboxServices.SpeechRecognizer>();
        services.AddSingleton<iTerminal.Application.Media.Speech.IMicrophoneCaptureFactory, SandboxServices.Microphone>();
        // Neither the translation API nor the local model is asked: both providers give way to one that answers at once.
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions
            .RemoveAll<Presentation.Widgets.Services.Translation.ITranslationProvider>(services);
        services.AddSingleton<Presentation.Widgets.Services.Translation.ITranslationProvider, SandboxServices.Translation>();
        // AI queries in the file viewers: the model is not asked, a fixed draft answers at once, so no run reaches an AI provider.
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions
            .RemoveAll<iConsole.Tabular.IGridQueryAssistant>(services);
        services.AddSingleton<iConsole.Tabular.IGridQueryAssistant, SandboxServices.GridQueryAssistant>();
        services.AddSingleton<Presentation.Widgets.Services.Currency.ICurrencyRateProvider, SandboxServices.CurrencyRates>();
        // Tools > Weather: the forecast and the place search are answered from a fixed table, so no run reaches Open-Meteo.
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions
            .RemoveAll<Presentation.Widgets.Services.Weather.IForecastProvider>(services);
        services.AddSingleton<Presentation.Widgets.Services.Weather.IForecastProvider, SandboxServices.WeatherForecasts>();
        services.AddSingleton<Presentation.Widgets.Services.Encyclopedia.IEncyclopediaProvider, SandboxServices.Encyclopedia>();
        // Tools > Timetables: F8 would download the national timetable, so the sandbox refuses the download and no run reaches the network.
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions
            .RemoveAll<Presentation.Widgets.Services.Travel.IGtfsDownloader>(services);
        services.AddSingleton<Presentation.Widgets.Services.Travel.IGtfsDownloader, SandboxServices.TravelDownloader>();
        // The network tools would ping, resolve and query whois for the typed target: a fixed answer stands in, so no run reaches the network.
        services.AddSingleton<iTerminal.Application.Services.NetworkTools.INetworkToolService, SandboxServices.NetworkToolRunner>();
        // The file transfer would bind a port on the LAN and serve the selection: a fixed share stands in, so no run listens on a socket.
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions
            .RemoveAll<iTerminal.Application.Services.Sharing.IFileShareService>(services);
        services.AddSingleton<iTerminal.Application.Services.Sharing.IFileShareService, SandboxServices.FileShareStub>();
        services.AddSingleton<Presentation.Widgets.Services.YouTube.IYouTubeService, SandboxServices.YouTube>();
        // The benchmark's probes read the disk and the network: each one gives a fixed figure, so no run measures this machine.
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions
            .RemoveAll<iTerminal.Application.Services.Benchmark.IBenchmarkProbe>(services);
        foreach (iTerminal.Application.Services.Benchmark.IBenchmarkProbe probe in SandboxServices.BenchmarkProbes.All)
        {
            services.AddSingleton(probe);
        }
        services.AddSingleton<SandboxServices.Shell>();
        // The command log's shell session is a fake: no test starts a real sh or bash.
        services.AddSingleton<iTerminal.Application.Services.Shell.ILocalShellSessionService, SandboxServices.LocalShellSessions>();
        services.AddSingleton<iTerminal.Application.Services.Shell.IInteractiveShellService>(provider => provider.GetRequiredService<SandboxServices.Shell>());
        services.AddSingleton<SandboxServices.Launcher>();
        services.AddSingleton<iTerminal.Application.Services.FileAssociations.IFileLauncher>(provider => provider.GetRequiredService<SandboxServices.Launcher>());
        services.AddSingleton<SandboxServices.DockerCli>();
        services.AddSingleton<SandboxServices.VirtCli>();
        services.AddSingleton<iTerminal.Application.Services.VirtualMachines.IVirtualMachineService>(provider =>
        {
            // Every backend runs on the sandboxed CLI, whichever operating system the suite is on, so no test
            // reaches a real hypervisor. Only the system libvirt answers; the other two are left out of the list.
            var cli = provider.GetRequiredService<SandboxServices.VirtCli>();
            return new iTerminal.Application.Services.VirtualMachines.CombinedVirtualMachineService(
            [
                new iTerminal.Application.Services.VirtualMachines.LibvirtVirtualMachineService(cli, cli.LaunchViewer),
                new iTerminal.Application.Services.VirtualMachines.LibvirtVirtualMachineService(cli, cli.LaunchViewer,
                    iTerminal.Application.Services.VirtualMachines.LibvirtVirtualMachineService.SessionConnection,
                    iTerminal.Application.Services.VirtualMachines.LibvirtVirtualMachineService.BoxesLabel),
                new iTerminal.Application.Services.VirtualMachines.VirtualBoxVirtualMachineService(cli, cli.LaunchViewer),
            ]);
        });

        // No test asks the machine it runs on for its phones: mtp:// is there, and empty-handed.
        services.AddSingleton<iTerminal.Application.Services.Mtp.IMtpBackend>(
            new iTerminal.Application.Services.Mtp.UnavailableMtpBackend("No MTP devices in the test sandbox."));

        // No test browses a phone or a headset over Bluetooth: obex:// is there, and empty-handed.
        services.AddSingleton<iTerminal.Application.Services.Obex.IObexBackend>(
            new iTerminal.Application.Services.Obex.UnavailableObexBackend("No Bluetooth file transfer in the test sandbox."));

        // No test reaches Dropbox or Azure: their clients are there, and every request they make is refused.
        services.AddSingleton<iTerminal.Application.Services.Cloud.IDropboxFileSystemService>(
            new iTerminal.Infrastructure.Services.Cloud.DropboxFileSystemService(
                new iTerminal.Infrastructure.Services.Cloud.DropboxTokenProvider(new iTerminal.Application.Services.Cloud.OAuthClientOptions()),
                new SandboxServices.RefusedNetwork(),
                "https://api.dropboxapi.com",
                "https://content.dropboxapi.com"));
        services.AddSingleton<iTerminal.Application.Services.Cloud.IAzureBlobFileSystemService>(
            new iTerminal.Infrastructure.Services.Cloud.AzureBlobFileSystemService(
                account => new iTerminal.Application.Services.Cloud.AzureBlobCredentials(account, null, null),
                new SandboxServices.RefusedNetwork()));

        // No test reaches an NFS server: nfs:// is there, and every mount is refused.
        services.AddSingleton<iTerminal.Application.Services.Nfs.INfsMountFactory>(
            new iTerminal.Application.Services.Nfs.UnavailableNfsMountFactory("No NFS servers in the test sandbox."));

        // The clipboard stays in the process — a run must neither overwrite what the person
        // running it had copied nor paste what they had — and no test ejects, formats or
        // mounts anything of the machine it runs on.
        services.AddSingleton<iTerminal.Application.Services.Clipboard.IFileClipboardService, iTerminal.Application.Services.Clipboard.InProcessFileClipboardService>();
        services.AddSingleton<iConsole.Services.ITextClipboardService, iConsole.Services.InProcessTextClipboardService>();
        services.AddSingleton<SandboxServices.DriveActions>();
        services.AddSingleton<iTerminal.Application.Services.Drives.IDriveActionsService>(provider => provider.GetRequiredService<SandboxServices.DriveActions>());
        services.AddSingleton<iTerminal.Application.Services.AccessControl.IAccessControlService, SandboxServices.AccessControl>();
        // No test reads or removes the download mark of a file of the machine it runs on.
        services.AddSingleton<SandboxServices.FileOrigins>();
        services.AddSingleton<SandboxServices.YubiKeys>();
        services.AddSingleton<iTerminal.Application.Services.YubiKey.IYubiKeyService>(provider => provider.GetRequiredService<SandboxServices.YubiKeys>());
        services.AddSingleton<iTerminal.Application.Services.Origin.IFileOriginService>(provider => provider.GetRequiredService<SandboxServices.FileOrigins>());
        // No test scans for, pairs with or forgets a device of the machine it runs on.
        services.AddSingleton<iTerminal.Application.Services.Bluetooth.IBluetoothService, SandboxServices.Bluetooth>();
        // No test prints on, or lists the queue of, a printer of the machine it runs on.
        services.AddSingleton<SandboxServices.Printing>();
        services.AddSingleton<iTerminal.Application.Services.Printing.IPrintService>(provider => provider.GetRequiredService<SandboxServices.Printing>());
        // No test lists or scans on a scanner of the machine it runs on.
        services.AddSingleton<SandboxServices.Scanning>();
        services.AddSingleton<iTerminal.Application.Services.Scanning.IScanService>(provider => provider.GetRequiredService<SandboxServices.Scanning>());
        // No test lists, reads or deletes the alternate data streams or attributes of a real file.
        services.AddSingleton<SandboxServices.StreamAttributes>();
        services.AddSingleton<iTerminal.Application.Services.Streams.IStreamAttributeService>(provider => provider.GetRequiredService<SandboxServices.StreamAttributes>());
        services.AddSingleton<iTerminal.Application.Services.Mail.IMailService, SandboxServices.Mail>();
        services.AddSingleton<iTerminal.Application.Services.Web.IWebFetcher, SandboxServices.Web>();
        // No test asks VirusTotal about anything.
        services.AddSingleton<SandboxServices.HashReputation>();
        services.AddSingleton<iTerminal.Application.Services.Reputation.IHashReputationService>(provider => provider.GetRequiredService<SandboxServices.HashReputation>());
        services.AddSingleton<SandboxServices.SystemSettings>();
        services.AddSingleton<iTerminal.Application.Services.SystemSettings.ISessionEnvironment, SandboxServices.SessionEnvironment>();
        services.AddSingleton<iTerminal.Application.Services.SystemSettings.ISystemSettingsService>(provider => provider.GetRequiredService<SandboxServices.SystemSettings>());
        services.AddSingleton<SandboxServices.SystemSettings.UsersAndGroups>();
        services.AddSingleton<iTerminal.Application.Services.UsersAndGroups.IUserGroupService>(provider => provider.GetRequiredService<SandboxServices.SystemSettings.UsersAndGroups>());
        services.AddSingleton<SandboxServices.MalwareScanner>();
        services.AddSingleton<iTerminal.Application.Services.Defender.IMalwareScanService>(provider => provider.GetRequiredService<SandboxServices.MalwareScanner>());

        // A recycle bin of the sandbox's own, in the Windows format on every system: the
        // drive restores and deletes for good, and must never be let near the real one.
        services.AddSingleton<iTerminal.Application.Services.Recycle.IRecycleBinStore>(
            new iTerminal.Application.Services.Recycle.WindowsRecycleBinStore(() => [Path.Combine(root, "bin")]));

        // Where a local delete with the bin ticked goes on Linux: a Trash of the sandbox's own,
        // and no per-volume ones, so a run never puts anything in the user's real one.
        services.AddSingleton<iTerminal.Application.Services.Recycle.ITrashService>(
            new iTerminal.Application.Services.Recycle.FreedesktopTrash(Path.Combine(root, "trash"), () => [], 0));
        services.AddSingleton<iTerminal.Application.Services.Docker.IDockerDriveService>(provider =>
            new iTerminal.Infrastructure.Services.Docker.DockerDriveService(provider.GetRequiredService<SandboxServices.DockerCli>()));

        // Program.cs unlocks the store before the screen opens; the sandbox builds its own host, so it does the same,
        // on every launch.
        services.AddSingleton<IHostedService>(provider => new UnlockPasswordManager(provider.GetRequiredService<IPasswordManager>()));
    }

        /// <summary>Writes settings after the database exists and before the desktop starts.</summary>
        private sealed class UnlockPasswordManager(IPasswordManager passwordManager) : IHostedService
        {
            public Task StartAsync(CancellationToken cancellationToken)
            {
                passwordManager.Unlock();
                return Task.CompletedTask;
            }

            public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        }
}
