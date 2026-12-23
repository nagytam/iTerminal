using iTerminal.Application.AI;
using iTerminal.Infrastructure.AI;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace iTerminal.Core.Test.AI;

[TestClass]
public class AiProviderInstallerTest
{
    /// <summary>A local platform the installer is asked about: whether it is this computer, and whether it is installed.</summary>
    private sealed class FakeServer(string name, bool local, bool installed) : ILocalAiServer, IOllamaAiServer, IMlxAiServer
    {
        public string Name { get; } = name;

        public string Address => local ? "http://127.0.0.1:11434" : "http://ollama.example.invalid:11434";

        public string BaseUrl => Address + "/v1/";

        public bool IsSupported => true;

        public bool IsLocal => local;

        public int Installs { get; private set; }

        public Task<bool> IsInstalledAsync(CancellationToken cancellationToken) => Task.FromResult(installed);

        public Task<bool> IsReachableAsync(CancellationToken cancellationToken) => Task.FromResult(false);

        public Task InstallAsync(CancellationToken cancellationToken)
        {
            Installs++;
            return Task.CompletedTask;
        }

        public Task StartAsync(string? model, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    [TestMethod]
    public void AnOllamaOnAnotherComputer_CannotBeInstalledHere()
    {
        // The address is not this computer, so the server is never started here, whatever the program's state.
        var installer = new AiProviderInstaller(new FakeServer(LocalAiSources.Ollama, local: false, installed: true), new FakeServer(LocalAiSources.Mlx, local: true, installed: false));

        Assert.IsFalse(installer.CanInstall(LocalAiSources.Ollama));
    }

    [TestMethod]
    public async Task ARemoteEndpoint_IsNeverInstallable()
    {
        var installer = new AiProviderInstaller(new FakeServer(LocalAiSources.Ollama, local: true, installed: false));

        Assert.IsFalse(installer.CanInstall("Remote endpoint"));
        Assert.IsFalse(await installer.IsInstalledAsync("Remote endpoint", CancellationToken.None));
    }

    [TestMethod]
    public async Task MlxIsInstalledButNotStarted_WhenItIsNotThereYet()
    {
        var mlx = new FakeServer(LocalAiSources.Mlx, local: true, installed: false);
        var installer = new AiProviderInstaller(new FakeServer(LocalAiSources.Ollama, local: true, installed: false), mlx);
        var progress = new List<string>();

        Assert.IsTrue(installer.CanInstall(LocalAiSources.Mlx));
        await installer.InstallAsync(LocalAiSources.Mlx, new Progress<string>(progress.Add), CancellationToken.None);

        Assert.AreEqual(1, mlx.Installs);
    }

    [TestMethod]
    public void MlxIsNotInstallable_WhenItIsNotRegistered()
    {
        // Off macOS there is no MLX platform: the source is then not installable.
        var installer = new AiProviderInstaller(new FakeServer(LocalAiSources.Ollama, local: true, installed: false));

        Assert.IsFalse(installer.CanInstall(LocalAiSources.Mlx));
    }
}
