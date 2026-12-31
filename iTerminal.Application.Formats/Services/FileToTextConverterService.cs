using iConsole.Helper;
using iTerminal.Application.Formats.Xps;
using iConsole.Localization;
using iConsole.Model;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Exceptions;
using iConsole.Data;
using iConsole.Interfaces;
using System.Text;
using System.IO;
using HtmlAgilityPack;
using SkiaSharp;
using System.Diagnostics;
using System.Globalization;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Presentation;
using System.Reflection;
using iTerminal.Application.Formats.IWork;
using iTerminal.Application.Formats.Fonts;
using iTerminal.Application.Formats.Photoshop;
using iTerminal.Application.Formats.Cad;
using iTerminal.Application.Formats.Pdb;
using iTerminal.Application.Formats.Wasm;
using iTerminal.Application.Formats.Network;
using iTerminal.Application.Formats.Security;
using iTerminal.Application.Formats.EventLog;
using iTerminal.Application.Formats.R;
using iTerminal.Application.Formats.Sbom;
using iTerminal.Application.Formats.Ssh;
using iTerminal.Application.Formats.Mail;
using iTerminal.Application.Formats.Bibliography;
using iTerminal.Application.Formats.MacOs;
using iTerminal.Application.Formats.AssetCatalog;
using iTerminal.Application.Formats.Nib;
using iTerminal.Application.Formats.WebArchive;

using iConsole.Services;
namespace iTerminal.Application.Formats.Services;

public class FileToTextConverterService : IFileToTextConverterService
{
    private readonly XpsTextReader _xpsTextReader;

    /// <summary>Takes the XPS text reader, which the XPS text path reads through.</summary>
    public FileToTextConverterService(XpsTextReader xpsTextReader)
    {
        _xpsTextReader = xpsTextReader;
    }

    // Block characters ordered from light to dark, used for luminance mapping.
    private static readonly char[] AsciiRamp = [' ', '░', '▒', '▓', '█'];

    // Image extensions supported by SkiaSharp (based on Skia library).
    private static readonly HashSet<string> ImageExtensions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "bmp", "png", "jpg", "jpeg", "gif", "tiff", "tif",
            "webp", "ico", "cur", "dng", "heic", "heif"
        };

    // Native binary extensions whose metadata is displayed rather than raw bytes.
    private static readonly HashSet<string> AssemblyExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "dll", "exe", "so" };

    // Vector drawings are rendered as text art like the pictures; the renderer reads the document, never a path.
    private static readonly HashSet<string> SvgExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "svg" };

    private static readonly HashSet<string> FontExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "ttf", "otf", "woff", "woff2" };

    private static readonly HashSet<string> PhotoshopExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "psd" };

    private static readonly HashSet<string> WordExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "docx", "docm", "dotx", "dotm" };

    // The flat forms (.fodt and the rest) hold the same XML as the zipped OpenDocument files, without the zip.
    private static readonly HashSet<string> OpenDocumentTextExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "odt", "ott", "fodt" };

    private static readonly HashSet<string> OpenDocumentSpreadsheetExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "ods", "ots", "fods" };

    private static readonly HashSet<string> SpreadsheetExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "xlsx", "xlsm", "xltx", "xltm" };

    private static readonly HashSet<string> PresentationExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "pptx", "pptm", "potx", "potm", "ppsx", "ppsm" };

    private static readonly HashSet<string> OpenDocumentPresentationExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "odp", "otp", "fodp" };

    private static readonly HashSet<string> EpubExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "epub" };

    private static readonly HashSet<string> RtfExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "rtf" };

    // The Word, Excel and PowerPoint templates and shows share the binary layout of their documents.
    private static readonly HashSet<string> LegacyWordExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "doc", "dot" };

    private static readonly HashSet<string> LegacySpreadsheetExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "xls", "xlt" };

    private static readonly HashSet<string> LegacyPresentationExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "ppt", "pot", "pps" };

    private static readonly HashSet<string> OpenDocumentDrawingExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "odg", "otg", "fodg" };

    private static readonly HashSet<string> XpsExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "xps", "oxps" };

    private static readonly HashSet<string> MessageExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "eml" };

    private static readonly HashSet<string> OutlookMessageExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "msg" };

    private static readonly HashSet<string> Fb2Extensions =
        new(StringComparer.OrdinalIgnoreCase) { "fb2" };

    private static readonly HashSet<string> KindleExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "mobi", "azw", "azw3" };

    private static readonly HashSet<string> IWorkExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "pages", "numbers", "key" };

    private static readonly HashSet<string> AccessExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "mdb", "accdb" };

    private static readonly HashSet<string> OpenDocumentFormulaExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "odf" };

    private static readonly HashSet<string> OpenDocumentMasterExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "odm" };

    private static readonly HashSet<string> VCardExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "vcf" };

    private static readonly HashSet<string> ICalendarExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "ics" };

    private static readonly HashSet<string> MboxExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "mbox" };

    private static readonly HashSet<string> ShellLinkExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "lnk" };

    // Apple disk images (UDIF) and flat installer packages (xar). A file without the format's header is shown as text.
    private static readonly HashSet<string> DiskImageExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "dmg" };

    private static readonly HashSet<string> MacOsPackageExtensions =
        new(StringComparer.OrdinalIgnoreCase) { "pkg" };

    // Apple's binary and compiled formats, each shown as a summary of its structure: a font collection, a Mac resource-fork
    // font, an icon file, a compiled AppleScript, a Mail message, a Safari web archive, a compiled asset catalog and the nibs
    // of a storyboard. A file that is not what its name says falls back to the text view inside each summary.
    private static readonly Dictionary<string, Func<byte[], IReadOnlyList<string>>> AppleSummaries =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["ttc"] = TrueTypeCollection.Summarize,
            ["dfont"] = ResourceForkFontSummary.Summarize,
            ["icns"] = IcnsSummary.Summarize,
            ["scpt"] = CompiledScriptSummary.Summarize,
            ["emlx"] = EmlxReader.Read,
            ["webarchive"] = WebArchiveReader.Read,
            ["car"] = AssetCatalogSummary.Summarize,
            ["nib"] = NibArchiveSummary.Summarize,
            ["storyboardc"] = CompiledStoryboardSummary.Summarize,
        };

    /// <summary>
    /// Formats whose text is read from their structure rather than from the bytes as a code page: an RTF file carries
    /// its own code page, and an e-mail, e-book or XPS document its own charsets, so a code page chosen for it means
    /// nothing either.
    /// </summary>
    private static bool IsStructuredExtension(string extension) =>
        WordExtensions.Contains(extension)
        || OpenDocumentTextExtensions.Contains(extension)
        || SpreadsheetExtensions.Contains(extension)
        || OpenDocumentSpreadsheetExtensions.Contains(extension)
        || PresentationExtensions.Contains(extension)
        || OpenDocumentPresentationExtensions.Contains(extension)
        || EpubExtensions.Contains(extension)
        || RtfExtensions.Contains(extension)
        || LegacyWordExtensions.Contains(extension)
        || LegacySpreadsheetExtensions.Contains(extension)
        || LegacyPresentationExtensions.Contains(extension)
        || OpenDocumentDrawingExtensions.Contains(extension)
        || XpsExtensions.Contains(extension)
        || MessageExtensions.Contains(extension)
        || OutlookMessageExtensions.Contains(extension)
        || Fb2Extensions.Contains(extension)
        || KindleExtensions.Contains(extension)
        || IWorkExtensions.Contains(extension)
        || AccessExtensions.Contains(extension)
        || OpenDocumentFormulaExtensions.Contains(extension)
        || OpenDocumentMasterExtensions.Contains(extension)
        || VCardExtensions.Contains(extension)
        || ICalendarExtensions.Contains(extension)
        || MboxExtensions.Contains(extension)
        || ShellLinkExtensions.Contains(extension)
        || DiskImageExtensions.Contains(extension)
        || MacOsPackageExtensions.Contains(extension)
        || AppleSummaries.ContainsKey(extension);

    /// <summary>
    /// True for an exception that means a reader could not make sense of the bytes. A reader is meant to throw
    /// <see cref="FormatException"/>, but a damaged file can reach an index, a date or a decompressor first.
    /// </summary>
    private static bool IsReaderFailure(Exception exception) =>
        exception is not (OutOfMemoryException or OperationCanceledException);

    private static void AddLines(ITextModel textModel, IReadOnlyList<string> lines)
    {
        foreach (string line in lines)
        {
            textModel.Lines.Add(line);
        }
    }

    /// <summary>
    /// True when the viewer shows this file's bytes as text, so that a code page means something for
    /// it — not for a PDF, an Office document, an image or a binary, whose text is read by other means.
    /// </summary>
    public bool IsEncodingRelevant(Url? url) =>
        url is not null
        && !url.Extension.Equals("pdf", StringComparison.OrdinalIgnoreCase)
        && !IsStructuredExtension(url.Extension)
        && !ImageExtensions.Contains(url.Extension)
        && !SvgExtensions.Contains(url.Extension)
        && !FontExtensions.Contains(url.Extension)
        && !WasmModuleSummary.Extensions.Contains(url.Extension)
        && !PacketCaptureSummary.Extensions.Contains(url.Extension)
        && !EventLogSummary.Extensions.Contains(url.Extension)
        && !RSerializationSummary.Extensions.Contains(url.Extension)
        && !PkiContainerSummary.Applies(url.Name)
        && !PhotoshopExtensions.Contains(url.Extension)
        && !AssemblyExtensions.Contains(url.Extension);

    /// <summary>True for the binaries whose F3 view adds a disassembly after the metadata page.</summary>
    public bool HasDisassembly(Url? url) =>
        url is not null && AssemblyExtensions.Contains(url.Extension);

    /// <summary>True for a <c>.pdb</c> file, whose F3 view is its debug symbol summary (<see cref="PdbFileSummary"/>).</summary>
    public bool HasPdbSummary(Url? url) =>
        url is not null && PdbFileSummary.Extensions.Contains(url.Extension);

    public async Task ReadPdbForViewerAsync(Url url, IFileSystem fileSystem, ITextModel textModel)
    {
        textModel.Lines.Clear();
        var memoryFile = await fileSystem.ReadFileAsync(url);
        if (memoryFile?.Content is null)
        {
            return;
        }

        // The summary is read from the bytes, so a file on an SSH, archive or memory drive reads the same as one on disk.
        byte[] content = memoryFile.Content;
        IReadOnlyList<string> lines;
        try
        {
            lines = await Task.Run(() => PdbFileSummary.Summarize(content));
        }
        catch (Exception exception) when (IsReaderFailure(exception))
        {
            // Neither debug symbol format: a .pdb that is really text (or anything else) is shown as text, as before.
            await ReadTextFileAsync(url, fileSystem, textModel);
            return;
        }

        AddLines(textModel, lines);
    }

    public async Task<IReadOnlyList<string>> BuildDisassemblyAsync(Url? url, IFileSystem fileSystem, CancellationToken cancellationToken)
    {
        if (url is null || !HasDisassembly(url) || !await fileSystem.ExistsFileAsync(url, cancellationToken))
        {
            return [];
        }

        var file = await fileSystem.ReadFileAsync(url, cancellationToken);
        if (file?.Content is null)
        {
            return [ViewerText.Get("File.CouldNotRead", "Could not read file.")];
        }

        // Only the bytes are read, so the result is the same for a file on an SSH, archive or memory drive.
        return Disassembly.DisassemblyBuilder.Build(file.Content, cancellationToken);
    }

    /// <summary>True for a file named like a PDF, the only kind whose F3 view can carry a signature section.</summary>
    public bool HasPdfSignatures(Url? url) =>
        url is not null && url.Extension.Equals("pdf", StringComparison.OrdinalIgnoreCase);

    public async Task<IReadOnlyList<string>> BuildPdfSignatureLinesAsync(Url? url, IFileSystem fileSystem, CancellationToken cancellationToken)
    {
        if (url is null || !HasPdfSignatures(url) || !await fileSystem.ExistsFileAsync(url, cancellationToken))
        {
            return [];
        }

        // Only the bytes are read, so a PDF on an SSH, archive or memory drive is checked like a local one. The read stops at the size limit instead of loading a
        // file that would only be refused afterwards.
        byte[] content;
        try
        {
            using CappedStream capped = new(Pdf.PdfSignatureReader.MaxBytes);
            await fileSystem.StreamToAsync(url, capped, null, cancellationToken);
            content = capped.ToArray();
        }
        catch (CappedStream.LimitExceededException)
        {
            return Pdf.PdfSignatureReader.Describe(new Pdf.PdfSignatureReport([], 0, TooLarge: true));
        }

        if (!Pdf.PdfSignatureReader.LooksLikePdf(content))
        {
            return [];
        }

        return await Task.Run(
            () => Pdf.PdfSignatureReader.Describe(Pdf.PdfSignatureReader.Read(content, null, cancellationToken)),
            cancellationToken);
    }

    /// <summary>A write-only buffer that refuses to grow past a limit, so a read into it can be stopped early.</summary>
    private sealed class CappedStream(long limit) : MemoryStream
    {
        internal sealed class LimitExceededException : IOException;

        public override void Write(byte[] buffer, int offset, int count)
        {
            Check(count);
            base.Write(buffer, offset, count);
        }

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            Check(buffer.Length);
            base.Write(buffer);
        }

        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            Check(buffer.Length);
            return base.WriteAsync(buffer, cancellationToken);
        }

        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            Check(count);
            return base.WriteAsync(buffer, offset, count, cancellationToken);
        }

        private void Check(int adding)
        {
            if (Length + adding > limit)
            {
                throw new LimitExceededException();
            }
        }
    }

    public async Task ReadFileAsync(Url? url, IFileSystem fileSystem, ITextModel textModel)
    {
        textModel.Lines.Clear();
        if (url != null && await fileSystem.ExistsFileAsync(url, CancellationToken.None))
        {
            // The binary formats whose summary replaces their bytes come first; a file that is not what its name
            // says falls back to the text view inside each reader.
            if (PacketCaptureSummary.Extensions.Contains(url.Extension))
            {
                await ReadBinarySummaryAsync(url, fileSystem, textModel, PacketCaptureSummary.Summarize);
            }
            else if (EventLogSummary.Extensions.Contains(url.Extension))
            {
                await ReadBinarySummaryAsync(url, fileSystem, textModel, EventLogSummary.Summarize);
            }
            else if (RSerializationSummary.Extensions.Contains(url.Extension))
            {
                await ReadBinarySummaryAsync(url, fileSystem, textModel, content => RSerializationSummary.Summarize(url.Name, content));
            }
            else if (PkiContainerSummary.Applies(url.Name))
            {
                await ReadBinarySummaryAsync(url, fileSystem, textModel, content => PkiContainerSummary.Summarize(url.Name, content));
            }
            else if (AppleSummaries.TryGetValue(url.Extension, out Func<byte[], IReadOnlyList<string>>? appleSummary))
            {
                await ReadBinarySummaryAsync(url, fileSystem, textModel, appleSummary);
            }
            else if (TextSummarizerFor(url.Name) is { } summarize)
            {
                await ReadTextWithSummaryAsync(url, fileSystem, textModel, summarize);
            }
            else if (url.Extension.Equals("pdf", StringComparison.InvariantCultureIgnoreCase))
            {
                await ReadBinaryFileAsync(url, fileSystem, textModel, ReadPdfText);
            }
            else if (url.Extension.Equals("html", StringComparison.InvariantCultureIgnoreCase)
                  || url.Extension.Equals("htm", StringComparison.InvariantCultureIgnoreCase))
            {
                await ReadHtmlFileAsync(url, fileSystem, textModel);
            }
            else if (ImageExtensions.Contains(url.Extension))
            {
                await ReadImageFileAsync(url, fileSystem, textModel);
            }
            else if (SvgExtensions.Contains(url.Extension))
            {
                await ReadSvgFileAsync(url, fileSystem, textModel);
            }
            else if (FontExtensions.Contains(url.Extension))
            {
                await ReadFontFileAsync(url, fileSystem, textModel);
            }
            else if (PhotoshopExtensions.Contains(url.Extension))
            {
                await ReadPhotoshopFileAsync(url, fileSystem, textModel);
            }
            else if (ModelFileSummary.Extensions.Contains(url.Extension))
            {
                await ReadModelFileAsync(url, fileSystem, textModel);
            }
            else if (WasmModuleSummary.Extensions.Contains(url.Extension))
            {
                await ReadWasmFileAsync(url, fileSystem, textModel);
            }
            else if (AssemblyExtensions.Contains(url.Extension))
            {
                await ReadAssemblyMetadataAsync(url, fileSystem, textModel);
            }
            // The Open XML and OpenDocument renderers read the file's bytes, not its path, so a document on an SFTP,
            // SMB or archive drive is read the same way as a local one.
            else if (WordExtensions.Contains(url.Extension))
            {
                await ReadBinaryFileAsync(url, fileSystem, textModel, OfficeTextRenderer.RenderWord);
            }
            else if (OpenDocumentTextExtensions.Contains(url.Extension))
            {
                await ReadBinaryFileAsync(url, fileSystem, textModel, OfficeTextRenderer.RenderOpenDocumentText);
            }
            else if (SpreadsheetExtensions.Contains(url.Extension))
            {
                await ReadBinaryFileAsync(url, fileSystem, textModel, OfficeTextRenderer.RenderSpreadsheet);
            }
            else if (OpenDocumentSpreadsheetExtensions.Contains(url.Extension))
            {
                await ReadBinaryFileAsync(url, fileSystem, textModel, OfficeTextRenderer.RenderOpenDocumentSpreadsheet);
            }
            else if (PresentationExtensions.Contains(url.Extension))
            {
                await ReadBinaryFileAsync(url, fileSystem, textModel, OfficeTextRenderer.RenderPresentation);
            }
            else if (OpenDocumentPresentationExtensions.Contains(url.Extension))
            {
                await ReadBinaryFileAsync(url, fileSystem, textModel, OfficeTextRenderer.RenderOpenDocumentPresentation);
            }
            else if (EpubExtensions.Contains(url.Extension))
            {
                await ReadBinaryFileAsync(url, fileSystem, textModel, EpubTextReader.Read);
            }
            else if (RtfExtensions.Contains(url.Extension))
            {
                await ReadBinaryFileAsync(url, fileSystem, textModel, RtfTextReader.Read);
            }
            else if (LegacyWordExtensions.Contains(url.Extension))
            {
                await ReadBinaryFileAsync(url, fileSystem, textModel, LegacyOfficeTextRenderer.RenderWord);
            }
            else if (LegacySpreadsheetExtensions.Contains(url.Extension))
            {
                await ReadBinaryFileAsync(url, fileSystem, textModel, LegacyOfficeTextRenderer.RenderWorkbook);
            }
            else if (LegacyPresentationExtensions.Contains(url.Extension))
            {
                await ReadBinaryFileAsync(url, fileSystem, textModel, LegacyOfficeTextRenderer.RenderPresentation);
            }
            else if (OpenDocumentDrawingExtensions.Contains(url.Extension))
            {
                await ReadBinaryFileAsync(url, fileSystem, textModel, OfficeTextRenderer.RenderOpenDocumentDrawing);
            }
            else if (XpsExtensions.Contains(url.Extension))
            {
                await ReadBinaryFileAsync(url, fileSystem, textModel, _xpsTextReader.Read);
            }
            else if (MessageExtensions.Contains(url.Extension))
            {
                await ReadBinaryFileAsync(url, fileSystem, textModel, MimeMessageReader.Read);
            }
            else if (OutlookMessageExtensions.Contains(url.Extension))
            {
                await ReadBinaryFileAsync(url, fileSystem, textModel, OutlookMessageReader.Read);
            }
            else if (Fb2Extensions.Contains(url.Extension))
            {
                await ReadBinaryFileAsync(url, fileSystem, textModel, Fb2TextReader.Read);
            }
            else if (KindleExtensions.Contains(url.Extension))
            {
                await ReadBinaryFileAsync(url, fileSystem, textModel, MobiTextReader.Read);
            }
            else if (IWorkExtensions.Contains(url.Extension))
            {
                await ReadIWorkFileAsync(url, fileSystem, textModel);
            }
            else if (AccessExtensions.Contains(url.Extension))
            {
                ReadAccessFile(url, textModel);
            }
            else if (OpenDocumentFormulaExtensions.Contains(url.Extension))
            {
                await ReadBinaryFileAsync(url, fileSystem, textModel, OfficeTextRenderer.RenderOpenDocumentFormula);
            }
            else if (OpenDocumentMasterExtensions.Contains(url.Extension))
            {
                await ReadOpenDocumentMasterAsync(url, fileSystem, textModel);
            }
            else if (VCardExtensions.Contains(url.Extension))
            {
                await ReadBinaryFileAsync(url, fileSystem, textModel, VCardTextReader.Read);
            }
            else if (ICalendarExtensions.Contains(url.Extension))
            {
                await ReadBinaryFileAsync(url, fileSystem, textModel, ICalendarTextReader.Read);
            }
            else if (MboxExtensions.Contains(url.Extension))
            {
                await ReadBinaryFileAsync(url, fileSystem, textModel, MboxTextReader.Read);
            }
            else if (ShellLinkExtensions.Contains(url.Extension))
            {
                await ReadBinaryFileAsync(url, fileSystem, textModel, ShellLinkReader.Read);
            }
            else if (DiskImageExtensions.Contains(url.Extension))
            {
                await ReadMacOsFileAsync(url, fileSystem, textModel, DiskImageReader.IsDiskImage, DiskImageReader.Read);
            }
            else if (MacOsPackageExtensions.Contains(url.Extension))
            {
                await ReadMacOsFileAsync(url, fileSystem, textModel, FlatPackageReader.IsFlatPackage, FlatPackageReader.Read);
            }
            else
            {
                await ReadTextFileAsync(url, fileSystem, textModel);
            }
        }
    }

    private static List<string> ReadPdfText(byte[] content)
    {
        List<string> lines = [];
        try
        {
            using var pdf = PdfDocument.Open(content);
            foreach (var page in pdf.GetPages())
            {
                lines.AddRange(ContentOrderTextExtractor.GetText(page).Split(Environment.NewLine));
            }
        }
        catch (PdfDocumentEncryptedException)
        {
            lines.Add($"[{ViewerText.Get("Pdf.Encrypted", "This PDF is encrypted; its text cannot be read without the password")}]");
        }
        catch (Exception exception) when (IsReaderFailure(exception))
        {
            // The pages read before the damage stay.
            lines.Add($"[{ViewerText.Get("Pdf.Damaged", "This PDF could not be read; it may be damaged")}]");
        }

        return lines;
    }

    private static async Task ReadHtmlFileAsync(Url url, IFileSystem fileSystem, ITextModel textModel)
    {
        var memoryFile = await fileSystem.ReadFileAsync(url);
        if (memoryFile?.Content is not null)
        {
            string htmlContent = TextEncodings.Decode(memoryFile.Content, out var htmlEncoding);
            textModel.Encoding = htmlEncoding;

            var doc = new HtmlDocument();
            doc.LoadHtml(htmlContent);

            // Remove script and style nodes so their content is not included in the output.
            foreach (var node in doc.DocumentNode.SelectNodes("//script|//style") ?? Enumerable.Empty<HtmlNode>())
            {
                node.Remove();
            }

            var rawText = doc.DocumentNode.InnerText;
            rawText = rawText.ReplaceLineEndings();
            var lines = rawText.Split(Environment.NewLine);
            foreach (var line in lines)
            {
                var trimmed = System.Net.WebUtility.HtmlDecode(line).TrimEnd();
                if (!string.IsNullOrWhiteSpace(trimmed))
                {
                    textModel.Lines.Add(trimmed);
                }
            }
        }
    }

    /// <summary>
    /// Reads a file's bytes from whichever drive it is on and renders them. The renderers take bytes rather than a
    /// path, so a document on an SSH, archive or memory drive reads the same as one on disk.
    /// </summary>
    private static async Task ReadBinaryFileAsync(
        Url url,
        IFileSystem fileSystem,
        ITextModel textModel,
        Func<byte[], IReadOnlyList<string>> render)
    {
        var memoryFile = await fileSystem.ReadFileAsync(url);
        if (memoryFile?.Content is { } content)
        {
            AddLines(textModel, render(content));
        }
    }

    /// <summary>
    /// An iWork document is a zip, and is read as one. Anything else under a .pages, .numbers or .key name (a key file,
    /// say) is shown as plain text, as it was before these were read, so nothing that is not iWork is made worse.
    /// </summary>
    private static async Task ReadIWorkFileAsync(Url url, IFileSystem fileSystem, ITextModel textModel)
    {
        var memoryFile = await fileSystem.ReadFileAsync(url);
        if (memoryFile?.Content is not { } content)
        {
            return;
        }

        if (IWorkTextReader.IsZip(content))
        {
            AddLines(textModel, IWorkTextReader.Read(content));
        }
        else
        {
            await ReadTextFileAsync(url, fileSystem, textModel);
        }
    }

    /// <summary>
    /// A disk image or a flat package is read as its format when its header is there, and otherwise as text, as a file
    /// with a .dmg or .pkg name that is not one of them was shown before.
    /// </summary>
    private static async Task ReadMacOsFileAsync(
        Url url,
        IFileSystem fileSystem,
        ITextModel textModel,
        Func<byte[], bool> recognises,
        Func<byte[], IReadOnlyList<string>> read)
    {
        var memoryFile = await fileSystem.ReadFileAsync(url);
        if (memoryFile?.Content is not { } content)
        {
            return;
        }

        if (recognises(content))
        {
            try
            {
                AddLines(textModel, read(content));
                return;
            }
            catch (Exception exception) when (IsReaderFailure(exception))
            {
                // A header that is right over a body that is not: shown as text, like any other unreadable file.
            }
        }

        await ReadTextFileAsync(url, fileSystem, textModel);
    }

    /// <summary>
    /// An Access database is opened by its path, as the SQLite viewer opens one, so only a file on this machine is read.
    /// Anything else says so rather than reading the wrong file.
    /// </summary>
    private static void ReadAccessFile(Url url, ITextModel textModel)
    {
        IReadOnlyList<string> lines = File.Exists(url.Path)
            ? AccessDatabaseTextReader.Read(url.Path)
            : [$"[{ViewerText.Get("File.AccessLocalOnly", "Access databases are read from a local file")}]"];
        AddLines(textModel, lines);
    }

    /// <summary>
    /// An OpenDocument master document shows its own text, then the text of each document its sections link to, read from
    /// the same folder. A linked document that links on again is not expanded, which keeps a loop of links finite.
    /// </summary>
    private async Task ReadOpenDocumentMasterAsync(Url url, IFileSystem fileSystem, ITextModel textModel)
    {
        var memoryFile = await fileSystem.ReadFileAsync(url);
        if (memoryFile?.Content is not { } content)
        {
            return;
        }

        var (ownLines, links) = OfficeTextRenderer.ReadOpenDocumentMaster(content);
        AddLines(textModel, ownLines);
        foreach (string href in links)
        {
            string name = Uri.UnescapeDataString(href);
            List<string> section = [];
            OfficeTextRenderer.AppendHeading(section, name);
            Url? linked = SiblingUrl(url, name);
            if (name.Contains("://", StringComparison.Ordinal) || linked is null)
            {
                section.Add($"[{ViewerText.Get("File.LinkedDocumentOutsideFolder", "The linked document is outside this file's folder")}]");
            }
            else if (!await fileSystem.ExistsFileAsync(linked, CancellationToken.None))
            {
                section.Add($"[{ViewerText.Get("File.LinkedDocumentMissing", "The linked document is not in this folder")}]");
            }
            else if (linked.Extension.Equals("odm", StringComparison.OrdinalIgnoreCase))
            {
                section.Add($"[{ViewerText.Get("File.NestedMasterNotExpanded", "A master document inside a master is not expanded")}]");
            }
            else
            {
                TextModel linkedText = new();
                await ReadFileAsync(linked, fileSystem, linkedText);
                section.AddRange(linkedText.Lines);
            }

            section.Add(string.Empty);
            AddLines(textModel, section);
        }
    }

    /// <summary>The URL of a file named <paramref name="name"/> in the same folder as <paramref name="url"/>, or null when the path has no folder.</summary>
    private static Url? SiblingUrl(Url url, string name)
    {
        string full = url.FullUrl;
        int cut = full.LastIndexOfAny(['/', '\\']);
        return cut < 0 ? null : new Url(full[..(cut + 1)] + name);
    }

    private static async Task ReadTextFileAsync(Url url, IFileSystem fileSystem, ITextModel textModel)
    {
        string[] lines;
        string memoryString;
        var memoryFile = await fileSystem.ReadFileAsync(url);
        if (memoryFile?.Content is not null)
        {
            memoryString = TextEncodings.Decode(memoryFile.Content, out var encoding);
            textModel.Encoding = encoding;
            textModel.LineEnding = LineEndings.Detect(memoryString);
            lines = LineEndings.Split(memoryString);
            foreach (var line in lines)
            {
                textModel.Lines.Add(line);
            }
        }
    }

    private static async Task ReadImageFileAsync(Url url, IFileSystem fileSystem, ITextModel textModel)
    {
        var memoryFile = await fileSystem.ReadFileAsync(url);
        if (memoryFile?.Content is null)
            return;

        byte[] content = memoryFile.Content;
        (SKBitmap? bitmap, bool tooLarge) = await Task.Run(() => DecodePicture(content));
        if (bitmap == null)
        {
            textModel.Lines.Add(tooLarge
                ? $"[{ViewerText.Get("Picture.TooLarge", "The picture is too large to draw")}]"
                : $"[{ViewerText.Get("Picture.NotDecoded", "The picture could not be decoded")}]");
            return;
        }

        AppendAsciiArt(bitmap, textModel);
    }

    /// <summary>The most pixels a picture may declare and still be decoded: 16384 × 16384, about 1 GB as a bitmap.</summary>
    private const long MaxPicturePixels = 16_384L * 16_384;

    /// <summary>
    /// Decodes a picture. The size its header declares is checked first, so a small damaged or hostile file cannot
    /// ask for gigabytes. A format Skia has no codec for (TIFF, say) gives no bitmap.
    /// </summary>
    private static (SKBitmap? Bitmap, bool TooLarge) DecodePicture(byte[] content)
    {
        try
        {
            using SKData data = SKData.CreateCopy(content);
            using SKCodec? codec = SKCodec.Create(data);
            if (codec is null)
            {
                return (null, false);
            }

            return (long)codec.Info.Width * codec.Info.Height > MaxPicturePixels
                ? (null, true)
                : (SKBitmap.Decode(content), false);
        }
        catch (Exception exception) when (IsReaderFailure(exception))
        {
            return (null, false);
        }
    }

    /// <summary>
    /// Draws a bitmap as text art: at most 120 columns, each cell the average of the pixels under it, shaded by luminance. The
    /// bitmap is disposed when this returns; every caller hands its bitmap over.
    /// </summary>
    internal static void AppendAsciiArt(SKBitmap bitmap, ITextModel textModel)
    {
        // Target width: cap at 120 columns; height is halved to compensate for
        // the ~2:1 character cell aspect ratio (tall characters, narrow pixels).
        const int maxColumns = 120;
        int sourceWidth = bitmap.Width;
        int sourceHeight = bitmap.Height;
        int targetWidth = Math.Min(sourceWidth, maxColumns);
        int targetHeight = (int)Math.Round(sourceHeight * (targetWidth / (double)sourceWidth) * 0.5);
        targetHeight = Math.Max(1, targetHeight);

        // Perform deterministic downsampling by averaging the source pixel
        // colors that map into each target cell (box filter). This produces
        // stable results across platforms and Skia versions.
        var sb = new StringBuilder(targetWidth);
        try
        {
            for (int ty = 0; ty < targetHeight; ty++)
            {
            sb.Clear();
            // source Y range (inclusive start, exclusive end)
            int srcY0 = (int)Math.Floor( ty     * (sourceHeight / (double)targetHeight));
            int srcY1 = (int)Math.Ceiling((ty + 1) * (sourceHeight / (double)targetHeight));
            srcY0 = Math.Max(0, Math.Min(sourceHeight, srcY0));
            srcY1 = Math.Max(0, Math.Min(sourceHeight, srcY1));

            for (int tx = 0; tx < targetWidth; tx++)
            {
                int srcX0 = (int)Math.Floor( tx     * (sourceWidth / (double)targetWidth));
                int srcX1 = (int)Math.Ceiling((tx + 1) * (sourceWidth / (double)targetWidth));
                srcX0 = Math.Max(0, Math.Min(sourceWidth, srcX0));
                srcX1 = Math.Max(0, Math.Min(sourceWidth, srcX1));

                // Average RGB over the source rectangle
                long sumR = 0, sumG = 0, sumB = 0;
                int count = 0;
                for (int sy = srcY0; sy < srcY1; sy++)
                {
                    for (int sx = srcX0; sx < srcX1; sx++)
                    {
                        var p = bitmap.GetPixel(sx, sy);
                        sumR += p.Red;
                        sumG += p.Green;
                        sumB += p.Blue;
                        count++;
                    }
                }

                if (count == 0)
                {
                    // Fallback to nearest neighbor if mapping produced empty region
                    int nx = Math.Min(sourceWidth - 1, (int)Math.Floor(tx * (sourceWidth / (double)targetWidth)));
                    int ny = Math.Min(sourceHeight - 1, (int)Math.Floor(ty * (sourceHeight / (double)targetHeight)));
                    var p = bitmap.GetPixel(nx, ny);
                    sumR = p.Red; sumG = p.Green; sumB = p.Blue; count = 1;
                }

                double avgR = sumR / (double)count;
                double avgG = sumG / (double)count;
                double avgB = sumB / (double)count;

                double luminance = 0.299 * avgR + 0.587 * avgG + 0.114 * avgB;
                // Use a deterministic floor-based mapping from [0,255] to ramp indices [0, N-1].
                // This avoids platform-dependent behavior of Math.Round and produces stable
                // results across runtime implementations and floating point edge cases.
                int index = (int)System.Math.Floor(luminance * AsciiRamp.Length / 256.0);
                index = System.Math.Clamp(index, 0, AsciiRamp.Length - 1);
                sb.Append(AsciiRamp[index]);
            }
                textModel.Lines.Add(sb.ToString());
            }
        }
        finally
        {
            try { bitmap.Dispose(); } catch {
                // Deliberately ignored: the failure leaves nothing to undo, so the operation is best effort.
            }
        }
    }

    private static async Task ReadSvgFileAsync(Url url, IFileSystem fileSystem, ITextModel textModel)
    {
        var memoryFile = await fileSystem.ReadFileAsync(url);
        if (memoryFile?.Content is null)
            return;

        SKBitmap? bitmap = await Task.Run(() => RenderSvg(memoryFile.Content));
        if (bitmap is null)
        {
            // A document the renderer rejects is shown as its text, as it was before SVG rendering.
            await ReadTextFileAsync(url, fileSystem, textModel);
            return;
        }

        AppendAsciiArt(bitmap, textModel);
    }

    /// <summary>
    /// Draws an SVG document on white, about 480 pixels wide (a taller one is kept under 4,000 pixels high). Null when the
    /// renderer rejects the document. The text art is at most 120 columns, so the extra pixels only sharpen the averages.
    /// </summary>
    internal static SKBitmap? RenderSvg(byte[] content)
    {
        try
        {
            using var stream = new MemoryStream(content);
            using var svg = new Svg.Skia.SKSvg();
            SKPicture? picture = svg.Load(stream);
            if (picture is null)
                return null;

            SKRect bounds = picture.CullRect;
            if (bounds.Width <= 0 || bounds.Height <= 0)
                return null;

            float scale = Math.Min(480f / bounds.Width, 4000f / bounds.Height);
            int width = Math.Max(1, (int)Math.Round(bounds.Width * scale));
            int height = Math.Max(1, (int)Math.Round(bounds.Height * scale));
            var bitmap = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Opaque));
            using var canvas = new SKCanvas(bitmap);
            canvas.Clear(SKColors.White);
            canvas.Scale(scale);
            canvas.Translate(-bounds.Left, -bounds.Top);
            canvas.DrawPicture(picture);
            return bitmap;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // Untrusted input: any failure of the renderer means the file is shown as text.
            return null;
        }
    }

    /// <summary>
    /// A drawing or 3D model: its summary first (<see cref="ModelFileSummary"/>), then, for a text format, its own text as
    /// before. A file the summary cannot read is shown as text.
    /// </summary>
    private static async Task ReadModelFileAsync(Url url, IFileSystem fileSystem, ITextModel textModel)
    {
        var memoryFile = await fileSystem.ReadFileAsync(url);
        if (memoryFile?.Content is null)
        {
            return;
        }

        byte[] content = memoryFile.Content;
        ModelFileSummary.Result summary;
        try
        {
            summary = await Task.Run(() => ModelFileSummary.Summarize(url.Extension, content));
        }
        catch (Exception exception) when (IsReaderFailure(exception))
        {
            await ReadTextFileAsync(url, fileSystem, textModel);
            return;
        }

        foreach (string line in summary.Lines)
        {
            textModel.Lines.Add(line);
        }

        if (summary.ShowSource)
        {
            textModel.Lines.Add(string.Empty);
            textModel.Lines.Add(ViewerText.Get("Model.Source", "Source text"));
            await ReadTextFileAsync(url, fileSystem, textModel);
        }
    }

    private static async Task ReadFontFileAsync(Url url, IFileSystem fileSystem, ITextModel textModel)
    {
        var memoryFile = await fileSystem.ReadFileAsync(url);
        if (memoryFile?.Content is null)
            return;

        // A WOFF web font is read as the sfnt font it wraps, so its names and its preview are those of the installed font.
        byte[] raw = memoryFile.Content;
        byte[] content = raw;
        FontInfo info;
        try
        {
            content = await Task.Run(() => WoffFile.Unwrap(raw));
            info = await Task.Run(() => FontFileReader.Read(content));
        }
        catch (Exception exception) when (IsReaderFailure(exception))
        {
            await ReadTextFileAsync(url, fileSystem, textModel);
            return;
        }

        AddFontLines(info, textModel);
        SKBitmap? sample = await Task.Run(() => RenderFontSample(content));
        if (sample is null)
        {
            textModel.Lines.Add(ViewerText.Get("Font.NoPreview", "The font could not be drawn for a preview."));
            return;
        }

        textModel.Lines.Add(string.Empty);
        AddHeading(textModel, ViewerText.Get("Font.Preview", "Preview"));
        AppendAsciiArt(sample, textModel);
    }

    private static async Task ReadWasmFileAsync(Url url, IFileSystem fileSystem, ITextModel textModel)
    {
        var memoryFile = await fileSystem.ReadFileAsync(url);
        if (memoryFile?.Content is null)
        {
            return;
        }

        byte[] content = memoryFile.Content;
        IReadOnlyList<string> lines;
        try
        {
            lines = await Task.Run(() => WasmModuleSummary.Summarize(content));
        }
        catch (Exception exception) when (IsReaderFailure(exception))
        {
            await ReadTextFileAsync(url, fileSystem, textModel);
            return;
        }

        AddLines(textModel, lines);
    }

    /// <summary>
    /// Reads a binary file and shows its summary. A file that the summary does not accept (a file with the extension
    /// but other bytes) is shown as text, as an unknown file would be.
    /// </summary>
    private static async Task ReadBinarySummaryAsync(
        Url url,
        IFileSystem fileSystem,
        ITextModel textModel,
        Func<byte[], IReadOnlyList<string>> summarize)
    {
        var memoryFile = await fileSystem.ReadFileAsync(url);
        if (memoryFile?.Content is not { } content)
        {
            return;
        }

        IReadOnlyList<string> lines;
        try
        {
            lines = await Task.Run(() => summarize(content));
        }
        catch (Exception exception) when (IsReaderFailure(exception))
        {
            await ReadTextFileAsync(url, fileSystem, textModel);
            return;
        }

        AddLines(textModel, lines);
    }

    /// <summary>The summary for a text file that is known by its name (a bibliography, a key file, a mail header block, an SBOM).</summary>
    private static Func<string, IReadOnlyList<string>>? TextSummarizerFor(string fileName)
    {
        if (SbomSummary.Applies(fileName))
        {
            return SbomSummary.Summarize;
        }

        if (SshKeySummary.Applies(fileName))
        {
            return SshKeySummary.Summarize;
        }

        if (MailHeaderSummary.Applies(fileName))
        {
            return MailHeaderSummary.Summarize;
        }

        return BibTexSummary.Applies(fileName) ? BibTexSummary.Summarize : null;
    }

    /// <summary>
    /// Reads a text file, then puts its summary above the text. The text is shown unchanged when the summary does not
    /// accept it, so a file that only looks like one of these formats is still shown in full.
    /// </summary>
    private static async Task ReadTextWithSummaryAsync(
        Url url,
        IFileSystem fileSystem,
        ITextModel textModel,
        Func<string, IReadOnlyList<string>> summarize)
    {
        await ReadTextFileAsync(url, fileSystem, textModel);
        IReadOnlyList<string> summary;
        try
        {
            summary = summarize(string.Join("\n", textModel.Lines));
        }
        catch (Exception exception) when (IsReaderFailure(exception))
        {
            return;
        }

        List<string> text = textModel.Lines.ToList();
        textModel.Lines.Clear();
        AddLines(textModel, summary);
        textModel.Lines.Add(string.Empty);
        AddLines(textModel, text);
    }

    private static void AddFontLines(FontInfo info, ITextModel textModel)
    {
        AddHeading(textModel, ViewerText.Get("Font.Names", "Names"));
        AddField(textModel, ViewerText.Get("Font.Family", "Family"), info.FamilyName);
        AddField(textModel, ViewerText.Get("Font.Style", "Style"), info.SubfamilyName);
        AddField(textModel, ViewerText.Get("Font.FullName", "Full name"), info.FullName);
        AddField(textModel, ViewerText.Get("Font.PostScript", "PostScript name"), info.PostScriptName);
        AddField(textModel, ViewerText.Get("Font.Version", "Version"), info.Version);
        AddField(textModel, ViewerText.Get("Font.Copyright", "Copyright"), info.Copyright);
        AddField(textModel, ViewerText.Get("Font.Designer", "Designer"), info.Designer);
        AddField(textModel, ViewerText.Get("Font.Manufacturer", "Manufacturer"), info.Manufacturer);
        AddField(textModel, ViewerText.Get("Font.License", "License"), info.License);
        textModel.Lines.Add(string.Empty);

        AddHeading(textModel, ViewerText.Get("Font.Design", "Design"));
        AddField(textModel, ViewerText.Get("Font.Format", "Outlines"), info.Outlines);
        AddField(textModel, ViewerText.Get("Font.UnitsPerEm", "Units per em"), info.UnitsPerEm > 0 ? info.UnitsPerEm.ToString("N0", CultureInfo.CurrentCulture) : null);
        AddField(textModel, ViewerText.Get("Font.Glyphs", "Glyphs"), info.GlyphCount.ToString("N0", CultureInfo.CurrentCulture));
        AddField(textModel, ViewerText.Get("Font.Characters", "Characters in the map"), info.CharacterCount.ToString("N0", CultureInfo.CurrentCulture));
        AddField(textModel, ViewerText.Get("Font.Weight", "Weight class"), info.Weight > 0 ? info.Weight.ToString(CultureInfo.InvariantCulture) : null);
        AddField(textModel, ViewerText.Get("Font.WidthClass", "Width class"), info.WidthClass > 0 ? info.WidthClass.ToString(CultureInfo.InvariantCulture) : null);
        AddField(textModel, ViewerText.Get("Font.Created", "Created"), info.Created?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        AddField(textModel, ViewerText.Get("Font.Modified", "Modified"), info.Modified?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        AddField(textModel, ViewerText.Get("Font.Embedding", "Embedding"), info.Embedding);
        textModel.Lines.Add(string.Empty);
    }

    /// <summary>The font drawn in two lines of sample text, wide enough for the text art. A font the system cannot load gives null.</summary>
    internal static SKBitmap? RenderFontSample(byte[] content)
    {
        try
        {
            using SKTypeface? typeface = SKTypeface.FromData(SKData.CreateCopy(content));
            if (typeface is null)
                return null;

            string[] lines = ["Aa Bb Cc 0123", "ABC ABC"];
            using var font = new SKFont(typeface, 110);
            float widest = lines.Max(line => font.MeasureText(line));
            float size = widest > 0 ? Math.Min(110f, 940f / widest * 110f) : 110f;
            font.Size = size;
            float step = size * 1.7f;
            int height = (int)(step * lines.Length) + 20;
            var bitmap = new SKBitmap(new SKImageInfo(1000, height, SKColorType.Rgba8888, SKAlphaType.Opaque));
            using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true };
            using var canvas = new SKCanvas(bitmap);
            canvas.Clear(SKColors.White);
            float y = size * 1.3f;
            foreach (string line in lines)
            {
                canvas.DrawText(line, 30f, y, SKTextAlign.Left, font, paint);
                y += step;
            }

            return bitmap;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return null;
        }
    }

    private static async Task ReadPhotoshopFileAsync(Url url, IFileSystem fileSystem, ITextModel textModel)
    {
        var memoryFile = await fileSystem.ReadFileAsync(url);
        if (memoryFile?.Content is null)
            return;

        byte[] content = memoryFile.Content;
        PsdDocument document;
        try
        {
            document = await Task.Run(() => PsdDocument.Parse(content));
        }
        catch (Exception exception) when (IsReaderFailure(exception))
        {
            await ReadTextFileAsync(url, fileSystem, textModel);
            return;
        }

        AddHeading(textModel, ViewerText.Get("Psd.Heading", "Photoshop file"));
        AddField(textModel, ViewerText.Get("Psd.Format", "Format"), document.Version == 2 ? "PSB" : "PSD");
        AddField(textModel, ViewerText.Get("Psd.Size", "Size"),
            ViewerText.Format("Psd.Pixels", "{0:N0} × {1:N0} pixels", document.Width, document.Height));
        AddField(textModel, ViewerText.Get("Psd.ColorMode", "Colour mode"), document.ColorMode);
        AddField(textModel, ViewerText.Get("Psd.Depth", "Depth"),
            ViewerText.Format("Psd.Bits", "{0} bits per channel", document.Depth));
        AddField(textModel, ViewerText.Get("Psd.Channels", "Channels"), document.Channels.ToString(CultureInfo.InvariantCulture));
        AddField(textModel, ViewerText.Get("Psd.Layers", "Layers"),
            document.LayerCount is { } layers ? layers.ToString("N0", CultureInfo.CurrentCulture) : ViewerText.Get("Psd.NoLayers", "none"));
        AddField(textModel, ViewerText.Get("Psd.Compression", "Compression"), document.Compression);
        textModel.Lines.Add(string.Empty);

        AddHeading(textModel, ViewerText.Get("Psd.Picture", "Merged picture"));
        if (document.Picture is { } picture)
        {
            // AppendAsciiArt disposes the bitmap; it is the only holder of it.
            AppendAsciiArt(picture, textModel);
            return;
        }

        textModel.Lines.Add("  " + document.PictureStatus switch
        {
            PsdPictureStatus.Compressed => ViewerText.Get("Psd.Compressed", "The picture is ZIP compressed, which this viewer does not read."),
            PsdPictureStatus.TooLarge => ViewerText.Get("Psd.TooLarge", "The picture is too large to draw."),
            PsdPictureStatus.Truncated => ViewerText.Get("Psd.Truncated", "The picture data ends before the picture does."),
            _ => ViewerText.Get("Psd.NotDrawn", "The picture is not drawn for this colour mode or depth."),
        });
    }

    private static async Task ReadAssemblyMetadataAsync(Url url, IFileSystem fileSystem, ITextModel textModel)
    {
        var memoryFile = await fileSystem.ReadFileAsync(url);
        if (memoryFile?.Content is null)
        {
            textModel.Lines.Add(ViewerText.Get("File.CouldNotRead", "Could not read file."));
            return;
        }

        // Write to a temp file so the reflection and diagnostics APIs can work on
        // any ContainerType (local, SSH, archive, memory drive, etc.).
        var tempPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()
            + "." + url.Extension);
        try
        {
            await File.WriteAllBytesAsync(tempPath, memoryFile.Content);
            BuildAssemblyMetadataLines(url, tempPath, memoryFile.Content.Length, textModel);
        }
        finally
        {
            try { File.Delete(tempPath); } catch { /* best-effort cleanup */ }
        }
    }

    private static void BuildAssemblyMetadataLines(Url url, string tempPath, long fileSize, ITextModel textModel)
    {
        AddHeading(textModel, ViewerText.Get("BinaryMetadata.File", "File"));
        AddField(textModel, ViewerText.Get("BinaryMetadata.Name", "Name"), url.Name);
        AddField(
            textModel,
            ViewerText.Get("BinaryMetadata.Size", "Size"),
            ViewerText.Format("BinaryMetadata.Bytes", "{0:N0} bytes", fileSize));
        textModel.Lines.Add(string.Empty);

        // ── File Version Info (works for any PE binary, managed or native) ──────
        try
        {
            var fvi = FileVersionInfo.GetVersionInfo(tempPath);
            AddHeading(textModel, ViewerText.Get("BinaryMetadata.FileVersionInfo", "File Version Info"));
            AddField(textModel, ViewerText.Get("BinaryMetadata.FileDescription", "File Description"), fvi.FileDescription);
            AddField(textModel, ViewerText.Get("BinaryMetadata.FileVersion", "File Version"), fvi.FileVersion);
            AddField(textModel, ViewerText.Get("BinaryMetadata.ProductName", "Product Name"), fvi.ProductName);
            AddField(textModel, ViewerText.Get("BinaryMetadata.ProductVersion", "Product Version"), fvi.ProductVersion);
            AddField(textModel, ViewerText.Get("BinaryMetadata.CompanyName", "Company Name"), fvi.CompanyName);
            AddField(textModel, ViewerText.Get("BinaryMetadata.LegalCopyright", "Legal Copyright"), fvi.LegalCopyright);
            AddField(textModel, ViewerText.Get("BinaryMetadata.LegalTrademarks", "Legal Trademarks"), fvi.LegalTrademarks);
            AddField(textModel, ViewerText.Get("BinaryMetadata.Comments", "Comments"), fvi.Comments);
            AddField(textModel, ViewerText.Get("BinaryMetadata.InternalName", "Internal Name"), fvi.InternalName);
            AddField(textModel, ViewerText.Get("BinaryMetadata.OriginalFilename", "Original Filename"), fvi.OriginalFilename);
            AddField(textModel, ViewerText.Get("BinaryMetadata.Language", "Language"), fvi.Language);
            textModel.Lines.Add(string.Empty);
        }
        catch (Exception ex)
        {
            textModel.Lines.Add(ViewerText.Format("File.FileVersionInfoUnavailable", "File version info unavailable: {0}", ex.Message));
            textModel.Lines.Add(string.Empty);
        }

        // ── Assembly Identity (managed .NET assemblies only) ──────────────────
        try
        {
            var asmName = AssemblyName.GetAssemblyName(tempPath);
            AddHeading(textModel, ViewerText.Get("BinaryMetadata.AssemblyIdentity", "Assembly Identity"));
            AddField(textModel, ViewerText.Get("BinaryMetadata.AssemblyName", "Assembly Name"), asmName.Name);
            AddField(textModel, ViewerText.Get("BinaryMetadata.Version", "Version"), asmName.Version?.ToString());
            AddField(textModel, ViewerText.Get("BinaryMetadata.Culture", "Culture"), string.IsNullOrEmpty(asmName.CultureName) ? "neutral" : asmName.CultureName);
            var pkt = asmName.GetPublicKeyToken();
            AddField(textModel, ViewerText.Get("BinaryMetadata.PublicKeyToken", "Public Key Token"), pkt is { Length: > 0 }
                ? BitConverter.ToString(pkt).Replace("-", string.Empty).ToLowerInvariant()
                : "null");
            AddField(textModel, ViewerText.Get("BinaryMetadata.ContentType", "Content Type"), asmName.ContentType.ToString());
            AddField(textModel, ViewerText.Get("BinaryMetadata.Flags", "Flags"), asmName.Flags.ToString());
            textModel.Lines.Add(string.Empty);
        }
        catch (BadImageFormatException)
        {
            textModel.Lines.Add(ViewerText.Get(
                "BinaryMetadata.NotManagedAssembly",
                "Note: Not a managed .NET assembly — no CLR identity available."));
            textModel.Lines.Add(string.Empty);
        }
        catch (Exception ex)
        {
            textModel.Lines.Add(ViewerText.Format("File.AssemblyIdentityUnavailable", "Assembly identity unavailable: {0}", ex.Message));
            textModel.Lines.Add(string.Empty);
        }
    }

    private static void AddHeading(ITextModel textModel, string heading) =>
        textModel.Lines.Add($"── {heading} {new string('─', Math.Max(0, 60 - heading.Length))}");

    private static void AddField(ITextModel textModel, string label, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            textModel.Lines.Add($"  {label,-22}{value}");
    }
}

internal static class ViewerText
{
    internal static string Get(string key, string fallback) =>
        UiText.Get("Viewer." + key, fallback);

    internal static string Format(string key, string fallback, params object?[] arguments)
    {
        string resourceKey = "Viewer." + key;
        if (UiText.Current is { } localizer && localizer.TryGet(resourceKey, out _))
        {
            return localizer.Get(resourceKey, arguments);
        }

        return string.Format(CultureInfo.CurrentCulture, fallback, arguments);
    }

    internal static string Heading(string key, string fallback)
    {
        string heading = Get(key, fallback);
        return $"── {heading} {new string('─', Math.Max(0, 60 - heading.Length))}";
    }
}
