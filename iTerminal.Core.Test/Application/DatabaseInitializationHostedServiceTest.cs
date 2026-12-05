using iTerminal.Infrastructure.Hosting;
using iTerminal.Domain.Data;
using iTerminal.Infrastructure.Data;
using iTerminal.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace iTerminal.Core.Test.Application;

[TestClass]
public class DatabaseInitializationHostedServiceTest
{
    private sealed class SqliteDbContextFactory : IDbContextFactory<iTerminalDbContext>
    {
        private readonly DbContextOptions<iTerminalDbContext> _options;

        public SqliteDbContextFactory(string databasePath)
        {
            DbContextOptionsBuilder<iTerminalDbContext> builder = new();
            builder.UseSqlite($"Data Source={databasePath}");
            _options = builder.Options;
        }

        public iTerminalDbContext CreateDbContext() => new(_options);

        public Task<iTerminalDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(CreateDbContext());
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task StartAsync_WhenDatabaseIsCreated_StampsTheSchemaInItsOwnTable()
    {
        string databasePath = Path.Combine(Path.GetTempPath(), $"DatabaseInitializationHostedServiceTest.{Guid.NewGuid():N}.sqlite");
        SqliteDbContextFactory factory = new(databasePath);

        try
        {
            DatabaseInitializationHostedService service = new(factory, new iTerminal.Application.Services.StartupWarningService());

            await service.StartAsync(CancellationToken.None);

            await using iTerminalDbContext context = await factory.CreateDbContextAsync();
            DatabaseMetadataEntry? modelHash = await context.DatabaseMetadata.FindAsync("ModelHash");
            Assert.IsNotNull(modelHash);
            Assert.IsFalse(string.IsNullOrWhiteSpace(modelHash.Value));
            Assert.IsFalse(
                context.Settings.Any(setting => setting.Key.StartsWith("__")),
                "The stamp must not be in the settings table, which another service owns and rewrites");
        }
        finally
        {
            Cleanup(databasePath);
        }
    }

    /// <summary>
    /// The regression that cost every cached row in the database. <see cref="Services.SettingsService"/>
    /// reads the settings table whole at start-up and writes its cache back later; while the schema
    /// stamp lived in that table, the stale value was read into the cache before the initializer
    /// replaced it and written back over the new one afterwards. Every subsequent start then saw a
    /// mismatch and recreated the database — so the music library, the playing queue and the folder
    /// cache were thrown away on every single run, while the settings themselves survived (they were
    /// in the cache) and hid it.
    /// </summary>
    [Timeout(60_000)]
    [TestMethod]
    public async Task StartAsync_AfterTheSettingsCacheIsWrittenBack_DoesNotRecreateTheDatabase()
    {
        string databasePath = Path.Combine(Path.GetTempPath(), $"DatabaseInitializationHostedServiceTest.{Guid.NewGuid():N}.sqlite");
        SqliteDbContextFactory factory = new(databasePath);

        try
        {
            DatabaseInitializationHostedService service = new(factory, new iTerminal.Application.Services.StartupWarningService());
            await service.StartAsync(CancellationToken.None);

            // A session: settings are read at start-up and flushed back by SettingsSynchronizationJob,
            // and something cached — here a music library row — is written in between.
            iTerminal.Infrastructure.Services.SettingsService settings = new(factory);
            settings.Set("LeftPanel", "musiccatalog://");

            await using (iTerminalDbContext seed = await factory.CreateDbContextAsync())
            {
                seed.MusicLibraryEntries.Add(new iTerminal.Domain.Data.Music.MusicLibraryEntry
                {
                    Path = @"C:\Music\song.mp3",
                    Title = "Song",
                    Artist = "Artist",
                    Album = "Album",
                });
                await seed.SaveChangesAsync();
            }

            settings.Write();

            // The next start-up.
            DatabaseInitializationHostedService restart = new(factory, new iTerminal.Application.Services.StartupWarningService());
            await restart.StartAsync(CancellationToken.None);

            await using iTerminalDbContext context = await factory.CreateDbContextAsync();
            Assert.AreEqual(1, context.MusicLibraryEntries.Count(), "A restart must not throw the indexed library away");
            Assert.AreEqual("musiccatalog://", context.Settings.Find("LeftPanel")?.Value);
        }
        finally
        {
            Cleanup(databasePath);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task StartAsync_LeavesObsoleteCacheEntriesForTheDelayedCleanUp()
    {
        string databasePath = Path.Combine(Path.GetTempPath(), $"DatabaseInitializationHostedServiceTest.{Guid.NewGuid():N}.sqlite");
        SqliteDbContextFactory factory = new(databasePath);

        try
        {
            // Both start-ups use a delay no stalled runner can outlast. The first one's clean-up is queued too: with the
            // default 10 s it ran on a Windows runner that paused for that long, and removed the seeded entry before the
            // assertion. The clean-up is queued, not run on the start-up path.
            TimeSpan neverWithinTheTest = TimeSpan.FromMinutes(10);
            await new DatabaseInitializationHostedService(factory, new iTerminal.Application.Services.StartupWarningService(), neverWithinTheTest)
                .StartAsync(CancellationToken.None);
            await SeedObsoleteWeatherAsync(factory);

            await new DatabaseInitializationHostedService(factory, new iTerminal.Application.Services.StartupWarningService(), neverWithinTheTest)
                .StartAsync(CancellationToken.None);

            await using iTerminalDbContext context = await factory.CreateDbContextAsync();
            Assert.AreEqual(1, context.CachedWeatherInfos.Count(), "The clean-up must not delay start-up");
        }
        finally
        {
            Cleanup(databasePath);
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task StartAsync_RemovesObsoleteCacheEntriesAfterTheCleanUpDelay()
    {
        string databasePath = Path.Combine(Path.GetTempPath(), $"DatabaseInitializationHostedServiceTest.{Guid.NewGuid():N}.sqlite");
        SqliteDbContextFactory factory = new(databasePath);

        try
        {
            await new DatabaseInitializationHostedService(factory, new iTerminal.Application.Services.StartupWarningService())
                .StartAsync(CancellationToken.None);
            await SeedObsoleteWeatherAsync(factory);

            await new DatabaseInitializationHostedService(
                factory, new iTerminal.Application.Services.StartupWarningService(), TimeSpan.FromMilliseconds(10))
                .StartAsync(CancellationToken.None);

            for (int attempt = 0; attempt < 200; attempt++)
            {
                await using iTerminalDbContext context = await factory.CreateDbContextAsync();
                if (!context.CachedWeatherInfos.Any())
                {
                    return;
                }

                await Task.Delay(50);
            }

            Assert.Fail("The obsolete weather entry was never removed");
        }
        finally
        {
            Cleanup(databasePath);
        }
    }

    private static async Task SeedObsoleteWeatherAsync(SqliteDbContextFactory factory)
    {
        await using iTerminalDbContext seed = await factory.CreateDbContextAsync();
        seed.CachedWeatherInfos.Add(new CachedWeatherInfo
        {
            LocationName = "Nowhere",
            TemperatureC = 1,
            CachedAtUtc = DateTime.UtcNow - TimeSpan.FromHours(2),
        });
        await seed.SaveChangesAsync();
    }

    private static void Cleanup(string databasePath)
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try
        {
            if (File.Exists(databasePath))
            {
                File.Delete(databasePath);
            }
        }
        catch (IOException)
        {
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task StopAsync_CompletesImmediately()
    {
        string databasePath = Path.Combine(Path.GetTempPath(), $"DatabaseInitializationHostedServiceTest.{Guid.NewGuid():N}.sqlite");
        SqliteDbContextFactory factory = new(databasePath);

        try
        {
            DatabaseInitializationHostedService service = new(factory, new iTerminal.Application.Services.StartupWarningService());

            await service.StopAsync(CancellationToken.None);

        }
        finally
        {
            Cleanup(databasePath);
        }
    }
}

