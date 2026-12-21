using iTerminal.Application.AI;
using iTerminal.Infrastructure.AI;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace iTerminal.Core.Test.AI;

[TestClass]
public class AiProviderInstallerTest
{
    private sealed class FakeOllamaRuntime : iTerminal.Application.Services.RuntimeDependencies.IOllamaRuntimeDependency
    {
        public string? Binary { get; set; }

        public string Id => "ollama";

        public string Name => "Ollama";

        public string Purpose => "A test stand-in";

        public string ExpectedVersion => "0.13.5";

        public bool IsCompatible(Version version) => true;

        public string? InstalledVersion() => Binary is null ? null : "0.13.5";

        public string? BinaryPath() => Binary;

        public string? ModelsDirectoryFor(string binaryPath) => null;

        public Task<IReadOnlyList<string>> ListVersionsAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<string>>([]);

        public Task InstallAsync(string version, IProgress<string> progress, CancellationToken cancellationToken) => Task.CompletedTask;

        public void Activate()
        {
        }

        public void Invalidate()
        {
        }
    }

    [TestMethod]
    public void AnOllamaOnAnotherComputer_CannotBeInstalledHere()
    {
        // The address is not this computer, so the server is never started here, whatever the program's state.
        var server = new OllamaServer(new Uri("http://ollama.example.invalid:11434/"));
        var installer = new AiProviderInstaller(new FakeOllamaRuntime { Binary = "/opt/ollama" }, server);

        Assert.IsFalse(installer.CanInstall(OllamaSource.Name));
    }

    [TestMethod]
    public void ARemoteEndpoint_IsNeverInstallable()
    {
        var installer = new AiProviderInstaller(new FakeOllamaRuntime(), new OllamaServer(new Uri("http://localhost:11434/")));

        Assert.IsFalse(installer.CanInstall("Remote endpoint"));
        Assert.IsFalse(installer.IsInstalled("Remote endpoint"));
    }

    [TestMethod]
    public void LlamaCpp_IsNotInstallableWithoutItsRuntime_AsOnMacOs()
    {
        var installer = new AiProviderInstaller(new FakeOllamaRuntime(), new OllamaServer(new Uri("http://localhost:11434/")), null, null);

        Assert.IsFalse(installer.CanInstall(LlamaCppSource.Name));
        Assert.IsFalse(installer.IsInstalled(LlamaCppSource.Name));
    }

    [TestMethod]
    public void Ollama_IsInstalledOnlyWhenItsProgramIsThere()
    {
        var runtime = new FakeOllamaRuntime();
        var installer = new AiProviderInstaller(runtime, new OllamaServer(new Uri("http://localhost:11434/")));

        Assert.IsFalse(installer.IsInstalled(OllamaSource.Name));

        runtime.Binary = "/opt/ollama";

        Assert.IsTrue(installer.IsInstalled(OllamaSource.Name));
    }

    [TestMethod]
    public async Task InstallingAnUninstallableSource_Throws()
    {
        var installer = new AiProviderInstaller(new FakeOllamaRuntime(), new OllamaServer(new Uri("http://ollama.example.invalid:11434/")));

        InvalidOperationException? thrown = null;
        try
        {
            await installer.InstallAsync(OllamaSource.Name, new Progress<string>(), CancellationToken.None);
        }
        catch (InvalidOperationException exception)
        {
            thrown = exception;
        }

        Assert.IsNotNull(thrown);
    }
}
