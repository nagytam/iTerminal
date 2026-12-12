using iTerminal.Presentation.Dialogs.Viewers;
using System.IO.Compression;
using Parquet.Serialization;

namespace iTerminal.Test;

/// <summary>
/// The editor, the viewer, the permissions dialog and the remote connection form, driven through the whole app
/// on a virtual terminal — a unit test of one control does not prove that a key reaches it through the dialogs.
/// </summary>
[TestClass]
public class EditorViewerAndPermissionsTest
{    private TerminalApp _app = null!;
    private string LfFile => Path.Combine(_app.LeftRoot, "lf.txt");

    [TestInitialize]
    public async Task StartAsync() => _app = await TerminalApp.StartAsync(seed: (left, _) =>
    {
        // Written with LF on purpose: on Windows an editor that saves with the system's break rewrites every line.
        File.WriteAllBytes(Path.Combine(left, "lf.txt"), System.Text.Encoding.UTF8.GetBytes("alpha\nbeta\n"));
        File.WriteAllBytes(Path.Combine(left, "hu.csv"), System.Text.Encoding.Latin1.GetBytes("t\u00fbr\u00f5,n\u00e9v\nalma,3\n"));
        File.WriteAllText(Path.Combine(left, "long.txt"), string.Join("\n", Enumerable.Range(0, 300).Select(i => "row " + i.ToString("000"))));
        using var database = new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(left, "shop.sqlite"),
            Pooling = false,
        }.ConnectionString);
        database.Open();
        using var create = database.CreateCommand();
        create.CommandText = "CREATE TABLE people (id INTEGER, name TEXT); INSERT INTO people VALUES (1, 'Ada');";
        create.ExecuteNonQuery();

        // A 3 x 4 x 5 cube where cube[i, j, k] = 100 i + 10 j + k, so a cell's value says which slice it is from.
        var cube = new double[3, 4, 5];
        for (int i = 0; i < 3; i++)
        {
            for (int j = 0; j < 4; j++)
            {
                for (int k = 0; k < 5; k++)
                {
                    cube[i, j, k] = (i * 100) + (j * 10) + k;
                }
            }
        }

        new PureHDF.H5File { ["cube"] = cube }.Write(Path.Combine(left, "cube.h5"));

        // A Parquet file with two rows, and a null in each nullable column of the second.
        ParquetSerializer.SerializeAsync(
            new[] { new ParquetRow { Id = 1, Name = "alpha", Score = 1.5 }, new ParquetRow { Id = 2, Name = null, Score = null } },
            Path.Combine(left, "table.parquet")).GetAwaiter().GetResult();

        // A bare ELF64 header (x86-64, little-endian, executable) and an "executable" cut off after its magic.
        byte[] elf = new byte[64];
        elf[0] = 0x7F;
        elf[1] = (byte)'E';
        elf[2] = (byte)'L';
        elf[3] = (byte)'F';
        elf[4] = 2;
        elf[5] = 1;
        elf[6] = 1;
        elf[16] = 2;
        elf[18] = 62;
        File.WriteAllBytes(Path.Combine(left, "tool.elf"), elf);
        File.WriteAllBytes(Path.Combine(left, "broken.exe"), [(byte)'M', (byte)'Z']);
        File.WriteAllBytes(Path.Combine(left, "report.xps"), XpsPackage());
        File.WriteAllText(Path.Combine(left, "server.pem"), CertificatePem());
        File.WriteAllText(Path.Combine(left, "key.pem"), PrivateKeyPem());
    });

    /// <summary>A self-signed certificate generated for the run, so no fixture holds real key material.</summary>
    private static string CertificatePem() => iConsole.Test.Core.Certificates.TestCertificates.SelfSignedRsaPem("e2e.test");

    private static string PrivateKeyPem()
    {
        using var key = System.Security.Cryptography.RSA.Create(2048);
        return key.ExportPkcs8PrivateKeyPem();
    }

    /// <summary>A two-page XPS package whose sequence is named through the root relationship, as a real one is.</summary>
    private static byte[] XpsPackage()
    {
        const string ns = "http://schemas.microsoft.com/xps/2005/06";
        using MemoryStream buffer = new();
        using (ZipArchive zip = new(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            Add("_rels/.rels", """
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="R1" Type="http://schemas.microsoft.com/xps/2005/06/fixedrepresentation" Target="/FixedDocSeq.fdseq"/>
                </Relationships>
                """);
            Add("FixedDocSeq.fdseq", $"""
                <FixedDocumentSequence xmlns="{ns}">
                  <DocumentReference Source="Documents/1/FixedDocument.fdoc"/>
                </FixedDocumentSequence>
                """);
            Add("Documents/1/FixedDocument.fdoc", $"""
                <FixedDocument xmlns="{ns}">
                  <PageContent Source="Pages/1.fpage"/>
                  <PageContent Source="Pages/2.fpage"/>
                </FixedDocument>
                """);
            Add("Documents/1/Pages/1.fpage", $"""
                <FixedPage xmlns="{ns}" Width="816" Height="1056">
                  <Glyphs OriginX="10" OriginY="50" UnicodeString="First page"/>
                </FixedPage>
                """);
            Add("Documents/1/Pages/2.fpage", $"""
                <FixedPage xmlns="{ns}" Width="816" Height="1056">
                  <Glyphs OriginX="10" OriginY="50" UnicodeString="Second page"/>
                </FixedPage>
                """);

            void Add(string name, string xml)
            {
                using StreamWriter writer = new(zip.CreateEntry(name).Open(), System.Text.Encoding.UTF8);
                writer.Write(xml);
            }
        }

        return buffer.ToArray();
    }

    [TestCleanup]
    public async Task StopAsync() => await (_app?.DisposeAsync() ?? ValueTask.CompletedTask);

    private async Task OpenInEditorAsync(string name, string expectedText)
    {
        await _app.SelectEntryAsync(name);
        Assert.IsTrue(await _app.PressAsync("F4"));
        await _app.WaitUntilAsync(() => _app.Driver.FocusedModal is iConsole.Dialogs.TextFileEditorDialog, "the editor to open");
        await _app.WaitForTextAsync(expectedText);
    }

    [Timeout(120_000)]
    [TestMethod]
    public async Task F8AndShiftF8InTheCsvViewerSwitchTheCodePageAndNeverReachDeleteOrSettings()
    {
        await _app.SelectEntryAsync("hu.csv");
        Assert.IsTrue(await _app.PressAsync("F3"));
        await _app.WaitUntilAsync(() => _app.Driver.FocusedModal is iTerminal.Presentation.Dialogs.Viewers.CsvViewerDialog, "the CSV viewer to open");

        Assert.IsTrue(await _app.PressAsync("Shift+F8"));
        Assert.IsTrue(_app.Driver.FocusedModal is iTerminal.Presentation.Dialogs.Viewers.CsvViewerDialog, "Shift+F8 is the settings chord outside this dialog");

        Assert.IsTrue(await _app.PressAsync("F8"));
        Assert.IsTrue(_app.Driver.FocusedModal is iTerminal.Presentation.Dialogs.Viewers.CsvViewerDialog, "F8 is Delete in the panels");
        Assert.IsTrue(File.Exists(Path.Combine(_app.LeftRoot, "hu.csv")));
    }

    [Timeout(120_000)]
    [TestMethod]
    public async Task F2InTheCsvViewerAsksForAFileNameAndWritesTheRowsOnScreen()
    {
        await _app.SelectEntryAsync("hu.csv");
        Assert.IsTrue(await _app.PressAsync("F3"));
        await _app.WaitUntilAsync(() => _app.Driver.FocusedModal is iTerminal.Presentation.Dialogs.Viewers.CsvViewerDialog, "the CSV viewer to open");
        await _app.WaitForTextAsync("alma");

        Assert.IsTrue(await _app.PressAsync("F2"));
        // The choice type is internal, so the dialog is recognised by its generic definition.
        await _app.WaitUntilAsync(() => _app.Driver.FocusedModal?.GetType() is { IsGenericType: true } modal
            && modal.GetGenericTypeDefinition() == typeof(iConsole.Prompts.SelectionPromptDialog<>), "the export format prompt");

        // Enter takes the first choice, CSV, which is selected by default.
        Assert.IsTrue(await _app.PressAsync("Enter"));
        await _app.WaitUntilAsync(() => _app.Driver.FocusedModal is iConsole.Prompts.TextPromptDialog<string>, "the file name prompt");

        // Enter takes the suggested name, hu-export.csv, which the prompt starts with.
        Assert.IsTrue(await _app.PressAsync("Enter"));
        string target = Path.Combine(_app.LeftRoot, "hu-export.csv");
        // The file exists as soon as it is created, while the app may still hold it open: wait until it can be read whole.
        const string expected = "tûrõ,név\r\nalma,3\r\n";
        await _app.WaitUntilAsync(() => ReadSharedOrNull(target) == expected, "the exported file to be written");
        Assert.AreEqual(expected, ReadSharedOrNull(target));
    }

    private static string? ReadSharedOrNull(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream, System.Text.Encoding.UTF8);
            return reader.ReadToEnd();
        }
        catch (IOException)
        {
            return null;
        }
    }

    [Timeout(120_000)]
    [TestMethod]
    public async Task F3OnASqliteFileOpensTheDatabaseViewerAndF4ShowsItsText()
    {
        await _app.SelectEntryAsync("shop.sqlite");
        Assert.IsTrue(await _app.PressAsync("F3"));
        await _app.WaitUntilAsync(() => _app.Driver.FocusedModal is iTerminal.Presentation.Dialogs.Viewers.SqliteViewerDialog, "the SQLite viewer to open");
        await _app.WaitForTextAsync("people");

        Assert.IsTrue(await _app.PressAsync("F4"));
        await _app.WaitUntilAsync(() => _app.Driver.FocusedModal is iTerminal.Presentation.Dialogs.Viewers.SqliteViewerDialog { IsTextMode: true }, "the text output");
    }

    /// <summary>
    /// Waits for <paramref name="text"/> to be in (or gone from) the viewer's grid. The first screen line is the viewer's title, which
    /// holds the path of the sandbox folder, whose random name can contain any short run of digits: a whole-screen wait for "234" then
    /// failed whenever the folder was called iTerminal.E2E.234…
    /// </summary>
    private Task WaitForGridAsync(string text, bool present) =>
        _app.WaitUntilAsync(() => _app.Driver.Screen.Lines.Skip(1).Any(l => l.Contains(text, StringComparison.Ordinal)) == present, present ? $"'{text}' in the grid" : $"'{text}' gone from the grid");

    [Timeout(120_000)]
    [TestMethod]
    public async Task F3OnAnHdf5FileShowsASliceAsAGridAndTheSliceKeysMoveThroughTheCube()
    {
        await _app.SelectEntryAsync("cube.h5");
        Assert.IsTrue(await _app.PressAsync("F3"));
        await _app.WaitUntilAsync(() => _app.Driver.FocusedModal is iTerminal.Presentation.Dialogs.Viewers.HdfViewerDialog, "the HDF5 viewer to open");
        await _app.WaitForTextAsync("/cube  float64 [3 × 4 × 5]");
        await _app.WaitForTextAsync("index 1 of 3");
        await WaitForGridAsync("34", present: true);
        Assert.IsFalse(_app.Driver.Screen.Lines.Skip(1).Any(l => l.Contains("134", StringComparison.Ordinal)), "slice 0 holds 0..34, never 134");

        // The typed keys: + steps the index of the leading dimension, and the next slice's cells are 100 more.
        Assert.IsTrue(await _app.PressAsync("+"));
        await _app.WaitForTextAsync("index 2 of 3");
        await WaitForGridAsync("134", present: true);

        // The layout-independent pair: Ctrl+Up steps the index too.
        Assert.IsTrue(await _app.PressAsync("Ctrl+Up"));
        await _app.WaitForTextAsync("index 3 of 3");
        await WaitForGridAsync("234", present: true);

        Assert.IsTrue(await _app.PressAsync("-"));
        await _app.WaitForTextAsync("index 2 of 3");
        await WaitForGridAsync("234", present: false);

        // The viewer is still the modal, and Esc closes it.
        Assert.IsTrue(_app.Driver.FocusedModal is iTerminal.Presentation.Dialogs.Viewers.HdfViewerDialog);
        Assert.IsTrue(await _app.PressAsync("Esc"));
        await _app.WaitUntilAsync(() => _app.Driver.FocusedModal is not iTerminal.Presentation.Dialogs.Viewers.HdfViewerDialog, "the HDF5 viewer to close");
    }

    [Timeout(120_000)]
    [TestMethod]
    public async Task F3OnAParquetFileShowsItsRowsWithTheSchemaAndEscClosesIt()
    {
        await _app.SelectEntryAsync("table.parquet");
        Assert.IsTrue(await _app.PressAsync("F3"));
        await _app.WaitUntilAsync(() => _app.Driver.FocusedModal is iTerminal.Presentation.Dialogs.Viewers.ParquetViewerDialog, "the Parquet viewer to open");
        await _app.WaitForTextAsync("2 rows, 3 columns");
        await WaitForGridAsync("Id (int64)", present: true);
        await WaitForGridAsync("alpha", present: true);

        // The viewer is still the modal, and Esc closes it.
        Assert.IsTrue(_app.Driver.FocusedModal is iTerminal.Presentation.Dialogs.Viewers.ParquetViewerDialog);
        Assert.IsTrue(await _app.PressAsync("Esc"));
        await _app.WaitUntilAsync(() => _app.Driver.FocusedModal is not iTerminal.Presentation.Dialogs.Viewers.ParquetViewerDialog, "the Parquet viewer to close");
    }

    [Timeout(120_000)]
    [TestMethod]
    public async Task F3OnACertificateFileShowsItsFieldsAndEscClosesIt()
    {
        await _app.SelectEntryAsync("server.pem");
        Assert.IsTrue(await _app.PressAsync("F3"));
        await _app.WaitUntilAsync(() => _app.Driver.FocusedModal is iTerminal.Presentation.Dialogs.Viewers.CertificateViewerDialog, "the certificate viewer to open");
        await _app.WaitForTextAsync("Subject: CN=e2e.test");
        await _app.WaitForTextAsync("Certificate 1 of 1");

        Assert.IsTrue(await _app.PressAsync("Esc"));
        await _app.WaitUntilAsync(() => _app.Driver.FocusedModal is not iTerminal.Presentation.Dialogs.Viewers.CertificateViewerDialog, "the certificate viewer to close");
    }

    [Timeout(120_000)]
    [TestMethod]
    public async Task F3OnAPrivateKeyFileOpensTheTextViewerAndShowsNoCertificate()
    {
        await _app.SelectEntryAsync("key.pem");
        Assert.IsTrue(await _app.PressAsync("F3"));
        await _app.WaitUntilAsync(() => _app.Driver.FocusedModal is iConsole.Dialogs.FileViewerDialog, "the text viewer to open for a key file");
        await _app.WaitForTextAsync("BEGIN PRIVATE KEY");

        Assert.IsTrue(await _app.PressAsync("Esc"));
        await _app.WaitUntilAsync(() => _app.Driver.FocusedModal is not iConsole.Dialogs.FileViewerDialog, "the text viewer to close");
    }

    [Timeout(120_000)]
    [TestMethod]
    public async Task F3OnAnXpsFileShowsItsPagesAndControlArrowsMoveBetweenThem()
    {
        await _app.SelectEntryAsync("report.xps");
        Assert.IsTrue(await _app.PressAsync("F3"));
        await _app.WaitUntilAsync(() => _app.Driver.FocusedModal is iTerminal.Presentation.Dialogs.Viewers.XpsViewerDialog, "the XPS viewer to open");
        await _app.WaitForTextAsync("First page");
        await _app.WaitForTextAsync("Page 1 of 2");

        Assert.IsTrue(await _app.PressAsync("Ctrl+Right"));
        await _app.WaitForTextAsync("Second page");
        await _app.WaitForTextAsync("Page 2 of 2");

        Assert.IsTrue(await _app.PressAsync("Ctrl+Left"));
        await _app.WaitForTextAsync("First page");

        Assert.IsTrue(await _app.PressAsync("Esc"));
        await _app.WaitUntilAsync(() => _app.Driver.FocusedModal is not iTerminal.Presentation.Dialogs.Viewers.XpsViewerDialog, "the XPS viewer to close");
    }

    [Timeout(120_000)]
    [TestMethod]
    public async Task F3OnAnElfFileShowsItsAnalysisAndEscClosesIt()
    {
        await _app.SelectEntryAsync("tool.elf");
        Assert.IsTrue(await _app.PressAsync("F3"));
        await _app.WaitUntilAsync(() => _app.Driver.FocusedModal is iTerminal.Presentation.Dialogs.Viewers.ExecutableAnalysisDialog, "the executable analysis to open");
        await _app.WaitForTextAsync("ELF64 little-endian, x86-64, 64 bytes");
        await _app.WaitForTextAsync("Hardening");
        await _app.WaitForTextAsync("Stack canary");

        Assert.IsTrue(await _app.PressAsync("Down"));
        Assert.IsTrue(_app.Driver.FocusedModal is iTerminal.Presentation.Dialogs.Viewers.ExecutableAnalysisDialog, "the grid keeps the keys inside the dialog");
        Assert.IsTrue(await _app.PressAsync("Esc"));
        await _app.WaitUntilAsync(() => _app.Driver.FocusedModal is not iTerminal.Presentation.Dialogs.Viewers.ExecutableAnalysisDialog, "the analysis to close");
    }

    [Timeout(120_000)]
    [TestMethod]
    public async Task F5OnAnElfAnalysisSwapsTheGridForADisassemblyListingAndBack()
    {
        await _app.SelectEntryAsync("tool.elf");
        Assert.IsTrue(await _app.PressAsync("F3"));
        await _app.WaitUntilAsync(() => _app.Driver.FocusedModal is iTerminal.Presentation.Dialogs.Viewers.ExecutableAnalysisDialog, "the executable analysis to open");
        var dialog = (iTerminal.Presentation.Dialogs.Viewers.ExecutableAnalysisDialog)_app.Driver.FocusedModal!;
        await _app.WaitForTextAsync("Hardening");

        Assert.IsTrue(await _app.PressAsync("F5"));
        Assert.IsTrue(dialog.IsShowingListing, "F5 shows the listing in place of the grid");
        await _app.WaitUntilAsync(() => dialog.ListingTask is null && dialog.Listing.TextModel.Lines.Count > 0, "the listing to land");
        Assert.IsFalse(dialog.Grid.IsVisible);

        Assert.IsTrue(await _app.PressAsync("F5"));
        Assert.IsFalse(dialog.IsShowingListing, "F5 again shows the analysis grid");
        await _app.WaitForTextAsync("Hardening");
        Assert.IsTrue(await _app.PressAsync("Esc"));
        await _app.WaitUntilAsync(() => _app.Driver.FocusedModal is not iTerminal.Presentation.Dialogs.Viewers.ExecutableAnalysisDialog, "the analysis to close");
    }

    [Timeout(120_000)]
    [TestMethod]
    public async Task F3OnATruncatedExecutableOpensTheAnalysisAndSaysItCannotBeRead()
    {
        await _app.SelectEntryAsync("broken.exe");
        Assert.IsTrue(await _app.PressAsync("F3"));
        await _app.WaitUntilAsync(
            () => _app.Driver.FocusedModal is iTerminal.Presentation.Dialogs.Viewers.ExecutableAnalysisDialog { Report: null } dialog
                && dialog.Status.Length > 0
                && !dialog.Status.StartsWith("Reading", StringComparison.Ordinal),
            "the analysis to report a failure");

        Assert.IsTrue(await _app.PressAsync("Esc"));
        await _app.WaitUntilAsync(() => _app.Driver.FocusedModal is not iTerminal.Presentation.Dialogs.Viewers.ExecutableAnalysisDialog, "the analysis to close");
    }

    [TestMethod]
    [Timeout(120_000)]
    public async Task TabIndents_CtrlSSaves_AndAnLfFileStaysLf()
    {
        await OpenInEditorAsync("lf.txt", "alpha");

        await _app.PressAsync("Tab");
        await _app.WaitUntilAsync(s => s.Lines.Any(l => l.Contains("    alpha", StringComparison.Ordinal)), "Tab to indent the first line");
        await _app.PressAsync("Ctrl+S");

        await _app.WaitUntilAsync(() => File.Exists(LfFile) && File.ReadAllText(LfFile).StartsWith("    alpha", StringComparison.Ordinal),
            "the file to be written");
        Assert.AreEqual("    alpha\nbeta\n", File.ReadAllText(LfFile), "saved with the break the file had, not the system's");
    }

    [Timeout(120_000)]
    [TestMethod]
    public async Task EscOnAChangedFileAsksAndDiscardLeavesTheFileAlone()
    {
        await OpenInEditorAsync("lf.txt", "alpha");
        await _app.PressAsync("Tab");
        await _app.WaitUntilAsync(s => s.Lines.Any(l => l.Contains("    alpha", StringComparison.Ordinal)), "the indent");

        await _app.PressAsync("Esc");

        await _app.WaitForTextAsync("has unsaved changes");
        Assert.IsTrue(_app.Driver.FocusedModal is iConsole.Dialogs.UnsavedChangesDialog, "the question has the keyboard");
        await _app.PressAsync("d");
        await _app.WaitForNoDialogAsync();
        Assert.AreEqual("alpha\nbeta\n", File.ReadAllText(LfFile));
    }

    [Timeout(120_000)]
    [TestMethod]
    public async Task EscOnAnUnchangedFileClosesWithoutAsking()
    {
        await OpenInEditorAsync("lf.txt", "alpha");

        await _app.PressAsync("Esc");

        await _app.WaitForNoDialogAsync();
    }

    [Timeout(120_000)]
    [TestMethod]
    public async Task EnterInTheEditorKeepsTheIndentOfTheLine()
    {
        await OpenInEditorAsync("lf.txt", "alpha");
        await _app.PressAsync("Tab");
        await _app.PressAsync("End");

        await _app.PressAsync("Enter");
        await _app.TypeAsync("x");
        await _app.PressAsync("Ctrl+S");

        await _app.WaitUntilAsync(() => File.ReadAllText(LfFile).Contains("x", StringComparison.Ordinal), "the file to be written");
        Assert.AreEqual("    alpha\n    x\nbeta\n", File.ReadAllText(LfFile));
    }

    [Timeout(120_000)]
    [TestMethod]
    public async Task EndAndHomeInTheEditorMoveWithinTheLine()
    {
        // A hidden hex editor used to keep the focus, and took these keys before the text editor saw them.
        await OpenInEditorAsync("lf.txt", "alpha");

        await _app.PressAsync("End");
        await _app.TypeAsync("x");
        await _app.PressAsync("Home");
        await _app.TypeAsync("y");
        await _app.PressAsync("Ctrl+S");

        await _app.WaitUntilAsync(() => File.ReadAllText(LfFile).Contains("y", StringComparison.Ordinal), "the file to be written");
        Assert.AreEqual("yalphax\nbeta\n", File.ReadAllText(LfFile));
    }

    [Timeout(120_000)]
    [TestMethod]
    public async Task F5InTheEditorGoesToALine()
    {
        await OpenInEditorAsync("long.txt", "row 000");

        await _app.PressAsync("F5");
        await _app.WaitUntilAsync(() => _app.Driver.FocusedModal is iConsole.Dialogs.GoToLineDialog, "the go-to-line question");
        await _app.TypeAsync("250");
        await _app.PressAsync("Enter");

        await _app.WaitForTextAsync("row 249");
    }

    [Timeout(120_000)]
    [TestMethod]
    public async Task TheViewerScrollsToTheEndAndBack()
    {
        await _app.SelectEntryAsync("long.txt");
        await _app.PressAsync("F3");
        await _app.WaitForTextAsync("row 000");

        await _app.PressAsync("Down");
        await _app.WaitUntilAsync(s => s.Lines.Any(l => l.Contains("Ln 2/300", StringComparison.Ordinal)), "Down to move the cursor");
        await _app.PressAsync("PageDown");
        await _app.WaitUntilAsync(s => !s.Contains("row 000"), "PageDown to move on");
        await _app.PressAsync("End");
        await _app.WaitForTextAsync("row 299");
        await _app.PressAsync("PageUp");
        await _app.WaitUntilAsync(s => !s.Contains("row 299"), "PageUp to move back");
        await _app.PressAsync("Home");
        await _app.WaitForTextAsync("row 000");
    }

    [Timeout(120_000)]
    [TestMethod]
    public async Task CtrlPInPropertiesOpensThePermissionsAndAnEntryCanBeAdded()
    {
        await _app.SelectEntryAsync("readme.txt");
        await _app.PressAsync("Ctrl+F12");
        await _app.WaitUntilAsync(() => _app.Driver.FocusedModal is iTerminal.Presentation.Dialogs.PropertiesDialog, "the properties");

        await _app.PressAsync("Ctrl+P");

        await _app.WaitUntilAsync(() => _app.Driver.FocusedModal is iTerminal.Presentation.Dialogs.AccessControlDialog, "the permissions");
        await _app.WaitForTextAsync("SANDBOX\\Owner");
        await _app.WaitForTextAsync("Inheriting entries from the parent folder");

        await _app.PressAsync("a");
        await _app.TypeAsync("Guests");
        await _app.PressAsync("Enter");

        await _app.WaitForTextAsync("Guests");
        await _app.WaitForTextAsync("Guests: Read.");
        await _app.PressAsync("Esc");
        await _app.WaitUntilAsync(() => _app.Driver.FocusedModal is iTerminal.Presentation.Dialogs.PropertiesDialog, "back in the properties");
    }

    [Timeout(120_000)]
    [TestMethod]
    public async Task AnFtpConnectionCanBeSavedFromTheRemoteConnectionsForm()
    {
        await _app.PressAsync("Alt+F2");
        await _app.WaitForTextAsync("Remote connections");
        await _app.PressAsync("n");
        await _app.TypeAsync("files");
        await _app.PressAsync("Tab");
        await _app.PressAsync("Right");
        await _app.PressAsync("Right");
        await _app.WaitForTextAsync("(default 21)");
        await _app.PressAsync("Tab");
        await _app.TypeAsync("ftp.example.com");

        await _app.PressAsync("Enter");

        await _app.WaitUntilAsync(s => s.Lines.Any(l => l.Contains("FTP", StringComparison.Ordinal) && l.Contains("files", StringComparison.Ordinal)),
            "the saved FTP entry in the list");
        await _app.WaitForTextAsync("opens ftp://ftp.example.com/");
    }

    [Timeout(60_000)]
    [TestMethod]
    public async Task CtrlShiftU_UpperCasesTheSelectionInTheEditor()
    {
        await OpenInEditorAsync("lf.txt", "alpha");

        await _app.PressAsync("Ctrl+A");
        await _app.PressAsync("Ctrl+Shift+U");

        await _app.WaitForTextAsync("ALPHA");
    }

    [Timeout(120_000)]
    [TestMethod]
    public async Task AFileChangedOnDiskWhileTheEditorIsOpenIsReloaded()
    {
        await OpenInEditorAsync("lf.txt", "alpha");

        // Another program saves the file; the editor has no edits, so it takes the new text on its own.
        File.WriteAllText(LfFile, "written elsewhere\n");

        await _app.WaitForTextAsync("written elsewhere");
    }

    public sealed class ParquetRow
    {
        public long Id { get; set; }

        public string? Name { get; set; }

        public double? Score { get; set; }
    }
}
