using iTerminal.Infrastructure.Services;
using iTerminal.Application.Services.RuntimeDependencies;
using iTerminal.Application.Services;
using iTerminal.Core.Services;

namespace iTerminal.Core.Test.Services.RuntimeDependencies;

[TestClass]
public class RuntimeDependencyServiceTest
{
    private static RuntimeDependencyService NewService(ISettingsService settings, FakeRuntimeDependency dependency) =>
        new(settings, [dependency]);

    [Timeout(60_000)]
    [TestMethod]
    public async Task OnlyTheDependenciesNamedAreInstalled()
    {
        var first = new FakeRuntimeDependency("1.63.0", "first");
        var second = new FakeRuntimeDependency("2.0.0", "second");
        var service = new RuntimeDependencyService(new SettingsService(), [first, second]);

        await service.InstallAsync(CancellationToken.None, ["second"]);

        Assert.AreEqual(0, first.Installs.Count);
        CollectionAssert.AreEqual(new[] { "2.0.0" }, second.Installs);
        Assert.AreEqual(RuntimeDependencyState.Missing, service.Statuses.Single(status => status.Id == "first").State);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void OnlyTheDependenciesNamedAreSkipped()
    {
        var settings = new SettingsService();
        var service = new RuntimeDependencyService(
            settings,
            [new FakeRuntimeDependency("1.63.0", "first"), new FakeRuntimeDependency("2.0.0", "second")]);

        service.SkipOffers(["first"]);

        Assert.AreEqual("1.63.0", settings.Get(RuntimeDependencyService.SkippedSettingPrefix + "first"));
        Assert.IsNull(settings.Get(RuntimeDependencyService.SkippedSettingPrefix + "second"));
        Assert.IsTrue(service.ShouldOfferAtStartup, "The one not skipped is still offered.");
    }

    [Timeout(20_000)]
    [TestMethod]
    public void StartingTheServiceDoesNotWaitForTheProbesButReadingTheStatusesDoes()
    {
        // Finding out what is installed starts programs and takes seconds: it must not hold up start-up.
        using var probeStarted = new ManualResetEventSlim();
        using var releaseProbe = new ManualResetEventSlim();
        var dependency = new FakeRuntimeDependency("1.63.0")
        {
            Probe = () =>
            {
                probeStarted.Set();
                releaseProbe.Wait();
                return "1.63.0";
            },
        };

        var service = NewService(new SettingsService(), dependency);

        Assert.AreEqual(1, dependency.Activations, "The installed version is still pointed at when the service starts.");
        Assert.IsTrue(probeStarted.Wait(TimeSpan.FromSeconds(10)), "The probe runs in the background.");

        releaseProbe.Set();

        Assert.AreEqual(RuntimeDependencyState.Installed, service.Statuses.Single().State, "A status read waits for the probe instead of reporting nothing.");
    }

    [Timeout(20_000)]
    [TestMethod]
    public void AProbeThatFailsDoesNotFailEveryLaterRead()
    {
        var dependency = new FakeRuntimeDependency("1.63.0") { Probe = () => throw new InvalidOperationException("probe failed") };

        var service = NewService(new SettingsService(), dependency);

        Assert.AreEqual(0, service.Statuses.Count);
        Assert.IsFalse(service.ShouldOfferAtStartup);
    }

    [Timeout(20_000)]
    [TestMethod]
    public async Task ASlowEarlierBuildDoesNotReplaceALaterOne()
    {
        using var firstProbeStarted = new ManualResetEventSlim();
        using var releaseFirstProbe = new ManualResetEventSlim();
        int calls = 0;
        var dependency = new FakeRuntimeDependency("1.63.0")
        {
            Probe = () =>
            {
                if (Interlocked.Increment(ref calls) == 1)
                {
                    firstProbeStarted.Set();
                    releaseFirstProbe.Wait();
                    return null;
                }

                return "1.63.0";
            },
        };
        var service = NewService(new SettingsService(), dependency);
        Assert.IsTrue(firstProbeStarted.Wait(TimeSpan.FromSeconds(10)));

        await service.CheckAsync(CancellationToken.None);
        releaseFirstProbe.Set();

        Assert.AreEqual(RuntimeDependencyState.Installed, service.Statuses.Single().State, "The first build saw the older state and finished last.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AMissingDependencyIsOfferedAtTheVersionTheBuildWasCompiledAgainst()
    {
        var dependency = new FakeRuntimeDependency("1.63.0");
        var service = NewService(new SettingsService(), dependency);

        RuntimeDependencyStatus status = service.Statuses.Single();

        Assert.AreEqual(RuntimeDependencyState.Missing, status.State);
        Assert.AreEqual("1.63.0", status.TargetVersion);
        Assert.IsTrue(service.ShouldOfferAtStartup);
        Assert.AreEqual(1, dependency.Activations, "The installed version is pointed at when the service starts.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ADependencyThatIsNotWantedYetIsListedButNotOfferedAtStartup()
    {
        var dependency = new FakeRuntimeDependency("1.63.0") { Published = ["1.63.0"], OfferAtStartup = false };
        var service = NewService(new SettingsService(), dependency);

        await service.CheckAsync(CancellationToken.None);

        Assert.AreEqual(RuntimeDependencyState.Missing, service.Statuses.Single().State);
        Assert.IsFalse(service.ShouldOfferAtStartup);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AMissingDependencyIsInstalledAtTheNewestVersionOnItsLine()
    {
        var dependency = new FakeRuntimeDependency("1.63.0") { Published = ["1.63.0", "1.63.4", "1.64.0"] };
        var service = NewService(new SettingsService(), dependency);

        await service.CheckAsync(CancellationToken.None);

        Assert.AreEqual(RuntimeDependencyState.Missing, service.Statuses.Single().State);
        Assert.AreEqual("1.63.4", service.Statuses.Single().TargetVersion);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AnUpToDateDependencyIsNotOffered()
    {
        var dependency = new FakeRuntimeDependency("1.63.0") { Installed = "1.63.0", Published = ["1.62.0", "1.63.0"] };
        var service = NewService(new SettingsService(), dependency);

        await service.CheckAsync(CancellationToken.None);

        Assert.AreEqual(RuntimeDependencyState.Installed, service.Statuses.Single().State);
        Assert.IsFalse(service.ShouldOfferAtStartup);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ANewerVersionOnTheSameLineIsAnUpdateAndALaterLineIsOnlyANote()
    {
        var dependency = new FakeRuntimeDependency("1.63.0")
        {
            Installed = "1.63.0",
            Published = ["1.63.0", "1.63.2", "1.63.3-beta.1", "1.64.0"],
        };
        var service = NewService(new SettingsService(), dependency);

        await service.CheckAsync(CancellationToken.None);

        RuntimeDependencyStatus status = service.Statuses.Single();
        Assert.AreEqual(RuntimeDependencyState.UpdateAvailable, status.State);
        Assert.AreEqual("1.63.2", status.TargetVersion, "A pre-release is not offered, and 1.64 is another line.");
        Assert.IsNotNull(status.Note);
        StringAssert.Contains(status.Note, "1.64.0");
        StringAssert.Contains(status.Note, "uses 1.63.0");
        Assert.IsTrue(service.ShouldOfferAtStartup);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task SkippingAnOfferHidesItUntilANewerVersionAppears()
    {
        var settings = new SettingsService();
        var dependency = new FakeRuntimeDependency("1.63.0") { Installed = "1.63.0", Published = ["1.63.1"] };
        var service = NewService(settings, dependency);
        await service.CheckAsync(CancellationToken.None);
        Assert.IsTrue(service.ShouldOfferAtStartup);

        service.SkipOffers();

        Assert.IsFalse(service.ShouldOfferAtStartup);
        Assert.IsFalse(NewService(settings, dependency).ShouldOfferAtStartup, "The skip is remembered by the next start.");

        dependency.Published = ["1.63.1", "1.63.2"];
        await service.CheckAsync(CancellationToken.None);
        Assert.IsTrue(service.ShouldOfferAtStartup, "A version newer than the skipped one is offered again.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task ASkipForGoodKeepsTheOfferAtEveryStartAndIsRemembered()
    {
        var settings = new SettingsService();
        var dependency = new FakeRuntimeDependency("1.63.0") { Installed = "1.63.0", Published = ["1.63.1"] };
        var service = NewService(settings, dependency);
        await service.CheckAsync(CancellationToken.None);

        service.SkipOffers();
        service.SetPermanentlySkipped("fake", true);

        Assert.IsTrue(service.IsPermanentlySkipped("fake"));
        Assert.IsTrue(service.ShouldOfferAtStartup, "A skip for good is still offered: the dialog lists it at every start.");
        Assert.IsTrue(NewService(settings, dependency).IsPermanentlySkipped("fake"), "The skip for good is remembered by the next start.");

        service.SetPermanentlySkipped("fake", false);

        Assert.IsFalse(service.IsPermanentlySkipped("fake"));
        Assert.IsFalse(service.ShouldOfferAtStartup, "Offering it again goes back to the one-version skip.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AVersionSeenByAnEarlierRunIsOfferedWithoutTheNetwork()
    {
        var settings = new SettingsService();
        settings.Set(RuntimeDependencyService.LatestSettingPrefix + "fake", "1.63.2");
        var dependency = new FakeRuntimeDependency("1.63.0") { Installed = "1.63.0" };

        var service = NewService(settings, dependency);

        Assert.AreEqual(RuntimeDependencyState.UpdateAvailable, service.Statuses.Single().State);
        Assert.AreEqual("1.63.2", service.Statuses.Single().TargetVersion);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AFailedCheckKeepsWhatIsInstalledAndSaysWhy()
    {
        var dependency = new FakeRuntimeDependency("1.63.0")
        {
            Installed = "1.63.0",
            ListFailure = new HttpRequestException("the network is unreachable"),
        };
        var service = NewService(new SettingsService(), dependency);

        await service.CheckAsync(CancellationToken.None);

        RuntimeDependencyStatus status = service.Statuses.Single();
        Assert.AreEqual(RuntimeDependencyState.Installed, status.State);
        StringAssert.Contains(status.Problem, "the network is unreachable");
        Assert.IsFalse(service.ShouldOfferAtStartup);
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task InstallingAMissingDependencyInstallsTheBuildsVersionAndLogsIt()
    {
        var dependency = new FakeRuntimeDependency("1.63.0");
        var service = NewService(new SettingsService(), dependency);

        await service.InstallAsync(CancellationToken.None);

        CollectionAssert.AreEqual(new[] { "1.63.0" }, dependency.Installs);
        Assert.AreEqual(RuntimeDependencyState.Installed, service.Statuses.Single().State);
        Assert.IsFalse(service.IsBusy);
        CollectionAssert.Contains(service.Log.ToList(), "Fake: installing 1.63.0");
        CollectionAssert.Contains(service.Log.ToList(), "fetching 1.63.0");
        Assert.IsTrue(service.IsInstalled("fake"));
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task AFailedInstallIsLoggedAndDoesNotEscape()
    {
        var dependency = new FakeRuntimeDependency("1.63.0") { InstallFailure = new IOException("disk is full") };
        var service = NewService(new SettingsService(), dependency);

        await service.InstallAsync(CancellationToken.None);

        Assert.AreEqual(RuntimeDependencyState.Missing, service.Statuses.Single().State);
        Assert.IsFalse(service.IsBusy, "A failed install releases the busy flag.");
        Assert.IsTrue(service.Log.Any(line => line.Contains("could not be installed: disk is full")));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void InvalidatingAnInstalledDependencyReportsItMissing()
    {
        var dependency = new FakeRuntimeDependency("1.63.0") { Installed = "1.63.0" };
        var service = NewService(new SettingsService(), dependency);

        service.InvalidateInstalled("fake");

        Assert.AreEqual(1, dependency.Invalidations);
        Assert.AreEqual(RuntimeDependencyState.Missing, service.Statuses.Single().State);
        Assert.IsTrue(service.ShouldOfferAtStartup);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void AMissingDependencyIsOfferedAtTheFirstLaunch()
    {
        var settings = new SettingsService();
        var service = NewService(settings, new FakeRuntimeDependency("1.63.0"));

        Assert.IsTrue(service.ShouldOfferAtStartup);
        Assert.IsNull(settings.Get(RuntimeDependencyService.StartupDismissedSetting));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ADismissedStartupOfferIsNotOfferedAgainAtLaterLaunches()
    {
        var settings = new SettingsService();
        var dependency = new FakeRuntimeDependency("1.63.0");
        var service = NewService(settings, dependency);
        Assert.IsTrue(service.ShouldOfferAtStartup);

        service.DismissStartupOffer();

        Assert.IsFalse(service.ShouldOfferAtStartup);
        Assert.IsFalse(NewService(settings, dependency).ShouldOfferAtStartup, "The dismissal is remembered by the next launch.");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void ADismissedStartupOfferIsOfferedAgainWhenTheMissingSetChanges()
    {
        var settings = new SettingsService();
        var first = new FakeRuntimeDependency("1.63.0", "first");
        NewService(settings, first).DismissStartupOffer();

        var second = new FakeRuntimeDependency("2.0.0", "second");
        var withNewlyMissing = new RuntimeDependencyService(settings, [first, second]);
        Assert.IsTrue(withNewlyMissing.ShouldOfferAtStartup, "A dependency that is newly missing is offered.");

        withNewlyMissing.DismissStartupOffer();
        first.Installed = "1.63.0";
        Assert.IsTrue(new RuntimeDependencyService(settings, [first, second]).ShouldOfferAtStartup, "Only the second is missing now, which is another set.");
    }
}
