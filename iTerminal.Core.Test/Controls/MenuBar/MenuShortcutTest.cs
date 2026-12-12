using iTerminal.Core.Test.Helper;
using iTerminal.Presentation.Dialogs.Viewers;
using iTerminal.Presentation.Model;
using iTerminal.Presentation.Dialogs;
using iTerminal.Presentation.Controls.MenuBar;
using iTerminal.Presentation.Commands;
using iTerminal.Infrastructure.Services;
using iTerminal.Application.Services;
using iConsole.Commands;
using iConsole.Controls;
using iConsole.Data;
using iConsole.Interfaces;
using iConsole.Services;
using iTerminal.Core.Commands;
using iTerminal.Core.Controls.MenuBar;
using iTerminal.Core.Model;
using iTerminal.Core.Services;
using Moq;
using static iTerminal.Core.Test.Helper.UiTestHelper;
using iTerminal.Core.Test.Dialogs;

namespace iTerminal.Core.Test.Controls.MenuBar;

/// <summary>
/// Every menu entry that names a shortcut ("Copy\tF5") names it in a string of its own, apart from
/// the key its command is actually bound to. These tests hold the two together, so a rebinding that
/// forgets the menu shows up here instead of as a menu that teaches the wrong key.
/// </summary>
[TestClass]
public class MenuShortcutTest
{
    internal static IEnumerable<MenuItem> Menus()
    {
        var theme = TestTheme();
        var contentModelService = Mock.Of<IContentModelService>();
        var guard = new Mock<IFrequentExecutionGuardService>();
        guard.Setup(g => g.Execute(It.IsAny<Action>())).Callback<Action>(a => a());

        var compression = new iTerminal.Infrastructure.Services.Archives.ArchiveCompressionService(
            new iTerminal.Core.Test.Helper.FakeProcessRunner(),
            new iTerminal.Infrastructure.Services.Archives.SevenZipArchiveWriter(new iTerminal.Core.Test.Helper.FakeProcessRunner(), () => null));
        yield return new FileMenuItem(LenientDialogCommands.Scope(null!, null!, null!, new CompressDialog(contentModelService, compression, null!, null!, Mock.Of<IBeepService>(),
                new DateTimeProviderService(), theme, null!, null!, null!, null!), new ExtractDialog(contentModelService,
                new iTerminal.Infrastructure.Services.Archives.ArchiveExtractionService(new iTerminal.Core.Test.Helper.FakeProcessRunner(), () => null),
                null!, null!, Mock.Of<IBeepService>(), new DateTimeProviderService(), theme, null!, null!, null!, null!), () => new OpenWithDialog(
                null!,
                new FileAssociationDialog(null!, Mock.Of<IBeepService>(), new DateTimeProviderService(), theme),
                theme), new CreateLinkDialog(null!, contentModelService, Mock.Of<IBeepService>(), new DateTimeProviderService(), theme), new PropertiesDialog(null!, contentModelService, Mock.Of<IBeepService>(), new DateTimeProviderService(), theme), new ChecksumDialog(null!, null!, null!, null!, Mock.Of<IBeepService>(), new DateTimeProviderService(), theme), new PrintDialog(Mock.Of<iTerminal.Application.Services.Printing.IPrintService>(), Mock.Of<ISettingsService>(), theme)), contentModelService, null!, null!, theme);
        yield return new EditMenuItem(LenientDialogCommands.Scope(null!, null!, null!, null!, new MarkPatternDialog(Mock.Of<IBeepService>(), new DateTimeProviderService(), theme), new MarkPatternDialog(Mock.Of<IBeepService>(), new DateTimeProviderService(), theme), new CompareFoldersDialog(contentModelService, new FileSystemResolver(null!, null!, null!, null!, contentModelService), theme)), contentModelService, theme);
        yield return new NavigateMenuItem(LenientDialogCommands.Scope(new SortDialog(new SettingsService(), theme)), contentModelService, null!, new DriveInfoModel(), null!, Mock.Of<IBeepService>(), new DateTimeProviderService(), new SettingsService(), guard.Object, Mock.Of<INetworkDiscoveryService>(), Mock.Of<INetworkProfileService>(), iTerminal.Core.Test.Dialogs.FolderSelectorTestHarness.EmptyRemoteConnections(), null!, null!, null!, theme, shellCommand: new iTerminal.Presentation.Commands.InteractiveShellCommand(contentModelService, Mock.Of<iTerminal.Application.Services.Shell.IInteractiveShellService>()));
        yield return new ToolsMenuItem(LenientDialogCommands.Scope(null!, null!, null!, null!, null!, null!, null!, null!, null!), contentModelService, theme);
        yield return new AboutMenuItem(LenientDialogCommands.Scope(null!, new CommandPaletteDialog(new SettingsService(), Mock.Of<IBeepService>(), new DateTimeProviderService(), theme)), null!, theme);
    }

    /// <summary>File > View on a certificate file opens it in the certificate viewer, not the text viewer.</summary>
    [TestMethod]
    [Timeout(60_000)]
    public async Task FileMenuView_OnACertificateFile_OpensTheCertificateViewer()
    {
        var theme = TestTheme();
        var path = Path.Combine(Path.GetTempPath(), $"MenuView_{Guid.NewGuid():N}.pem");
        File.WriteAllText(path, iConsole.Test.Core.Certificates.TestCertificates.SelfSignedRsaPem("menu.test"));

        try
        {
            var contentModel = new Mock<IContentModel>();
            contentModel.Setup(m => m.ExistsFile(It.IsAny<Url>())).Returns(true);
            contentModel.Setup(m => m.ExistsFileAsync(It.IsAny<Url>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
            var contentModelService = new Mock<IContentModelService>();
            contentModelService.Setup(s => s.FocusedFileUrl).Returns(new Url(path));
            contentModelService.Setup(s => s.GetFocusedModel()).Returns(contentModel.Object);
            var certificateDialog = new iTerminal.Presentation.Dialogs.Viewers.CertificateViewerDialog(theme, Mock.Of<iConsole.Services.INotificationService>(), new iTerminal.Application.Formats.Certificates.CertificateReader());
            var fileViewerDialog = new iConsole.Dialogs.FileViewerDialog(
                contentModelService: Mock.Of<IContentModelService>(),
                fileToTextConverterService: Mock.Of<iConsole.Services.IFileToTextConverterService>(),
                beepService: Mock.Of<iConsole.Services.IBeepService>(),
                dateTimeProviderService: new iConsole.Services.DateTimeProviderService(),
                themeService: theme);
            var fileMenu = new FileMenuItem(LenientDialogCommands.Scope(fileViewerDialog, null!, null!, certificateDialog), contentModelService.Object, fileViewerDialog, null!, theme);
            var control = new Mock<iConsole.Controls.IControl>();

            var view = fileMenu.Controls.OfType<MenuItem>().Where(LenientDialogCommands.HasTitle).Single(item => item.Text.StartsWith("View", StringComparison.Ordinal));
            var command = (ViewFileDialogCommand)view.Commands.Single();
            command.Control = control.Object;
            await command.RunAsync(null);

            Assert.AreEqual(path, certificateDialog.Url?.Path);
            control.Verify(c => c.ShowDialogAsync(certificateDialog, It.IsAny<iConsole.Controls.IControl?>()), Times.Once);
        }
        finally
        {
            File.Delete(path);
        }
    }

    internal static string Describe(Key key)
    {
        var parts = new List<string>();
        if (key.Control)
        {
            parts.Add("Ctrl");
        }

        if (key.Alt)
        {
            parts.Add("Alt");
        }

        if (key.Shift)
        {
            parts.Add("Shift");
        }

        parts.Add(key.ConsoleKey.ToString());
        return string.Join('+', parts);
    }

    /// <summary>A chord with its modifiers in a fixed order, so "Ctrl+Alt+X" and "Alt+Ctrl+X" compare equal.</summary>
    private static string Normalize(string chord)
    {
        var parts = chord.Split('+');
        var modifiers = parts[..^1].Select(p => p.ToLowerInvariant()).Order();
        return string.Join('+', modifiers.Append(parts[^1].ToLowerInvariant()));
    }

    /// <summary>The entries that run something, including those inside a submenu; a submenu's own title is not one.</summary>
    private static IEnumerable<MenuItem> Entries(MenuItem menu)
    {
        foreach (MenuItem item in menu.Controls.AsSnapshot().OfType<MenuItem>().Where(LenientDialogCommands.IsSupplied))
        {
            if (item.Controls.AsSnapshot().OfType<MenuItem>().Where(LenientDialogCommands.HasTitle).Any())
            {
                foreach (MenuItem child in Entries(item))
                {
                    yield return child;
                }
            }
            else if (item.Commands.Count > 0)
            {
                yield return item;
            }
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public void EveryAdvertisedShortcutIsTheKeyTheCommandIsBoundTo()
    {
        var mismatches = new List<string>();
        foreach (var menu in Menus())
        {
            foreach (var entry in Entries(menu))
            {
                var tab = entry.Text.IndexOf('\t');
                if (tab < 0)
                {
                    continue;
                }

                // The menu lists every key it advertises ("Ctrl+Shift+M / Ctrl+F7"), and so does KeyDisplayText.
                var advertised = entry.Text[(tab + 1)..];
                var advertisedKeys = advertised.Split(" / ", StringSplitOptions.RemoveEmptyEntries);
                var command = entry.Commands.FirstOrDefault();
                var bound = command?.KeyDisplayText.Split(" / ", StringSplitOptions.RemoveEmptyEntries) ?? [];
                var unbound = advertisedKeys.Where(key => !bound.Any(b => Normalize(b) == Normalize(key))).ToList();
                if (unbound.Count > 0)
                {
                    var actual = bound.Length == 0 ? "(none)" : string.Join(" / ", bound);
                    mismatches.Add($"{menu.Text} > {entry.Text[..tab]}: menu says {advertised}, command is bound to {actual}");
                }
            }
        }

        Assert.AreEqual(0, mismatches.Count, string.Join(Environment.NewLine, mismatches));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void EveryEntryWithABoundKeyAdvertisesIt()
    {
        var silent = new List<string>();
        foreach (var menu in Menus())
        {
            foreach (var entry in Entries(menu))
            {
                if (!entry.Text.Contains('\t') && entry.Commands.FirstOrDefault()?.Key is { } key)
                {
                    silent.Add($"{menu.Text} > {entry.Text} (bound to {Describe(key)})");
                }
            }
        }

        Assert.AreEqual(0, silent.Count, string.Join(Environment.NewLine, silent));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void EveryEntryRunsSomething()
    {
        foreach (var menu in Menus())
        {
            foreach (var entry in Entries(menu))
            {
                Assert.IsNotNull(entry.Commands.FirstOrDefault(), $"{menu.Text} > {entry.Text} has no command");
            }
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TheMenusAreInTheirUsualOrder()
    {
        CollectionAssert.AreEqual(
            new[] { "File", "Edit", "Navigate", "Tools", "Help" },
            Menus().Select(m => m.Text).ToArray());
    }
}
