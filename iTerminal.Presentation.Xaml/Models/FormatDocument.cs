using System.Globalization;
using System.Text;
using System.Text.Json;
using iTerminal.Application.Formats.Certificates;
using iTerminal.Application.Formats.Csv;
using iTerminal.Application.Formats.Dbf;
using iTerminal.Application.Formats.Executables;
using iTerminal.Application.Formats.Har;
using iTerminal.Application.Formats.Hdf;
using iTerminal.Application.Formats.Json;
using iTerminal.Application.Formats.Toml;
using iTerminal.Application.Formats.Yaml;
using iTerminal.Application.Formats.Markdown;
using iTerminal.Application.Formats.Ofx;
using iTerminal.Application.Formats.Qif;
using iTerminal.Application.Formats.Parquet;
using iTerminal.Application.Formats.Sqlite;
using iTerminal.Application.Formats.Xml;
using iTerminal.Application.Formats.Xps;
using iConsole.Structured;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A part of a viewed file (a table, a page, the source), read only when it is shown.</summary>
public sealed record FormatSection(string Name, Func<Task<IReadOnlyList<string>>> Load)
{
    /// <summary>The section as a table, when it is one that can be written as CSV, JSON or XML.</summary>
    public Func<(IReadOnlyList<string> Headers, IReadOnlyList<string[]> Rows)>? Data { get; init; }
}

/// <summary>The parts of a file of a known format, read with the shared format readers.</summary>
public static class FormatDocument
{
    private const int MaxRows = 10_000;
    private const int MaxColumns = 100;
    private const int MaxCells = 100_000;
    private const long MaxTextBytes = 16 * 1024 * 1024;

    /// <summary>The sections of the file, or null when no format viewer is meant for it.</summary>
    public static Func<Task<IReadOnlyList<FormatSection>>>? For(IServiceProvider services, string path)
    {
        if (CsvFileTypes.IsCsvFile(path))
        {
            var parsed = new Lazy<CsvDocument>(() => services.GetRequiredService<ICsvDocumentParser>().Parse(Text(path)));
            return () => Task.FromResult<IReadOnlyList<FormatSection>>(
            [
                Section("Table", () => Table(parsed.Value.Headers, parsed.Value.Rows)) with { Data = () => (parsed.Value.Headers, parsed.Value.Rows) },
            ]);
        }
        if (HarFileTypes.IsHarFile(path))
        {
            return () => One("Requests", () => Table(["#", "Method", "Status", "ms", "Size", "URL"],
                services.GetRequiredService<IHarDocumentParser>().Parse(Text(path)).Entries
                    .Select(e => new[] { $"{e.Number}", e.Method, $"{e.Status}", $"{e.TimeMs:0}", $"{e.Size}", e.Url }).ToList()));
        }
        if (JsonFileTypes.IsJsonFile(path))
        {
            return () => Tree(path, () =>
            {
                using var document = JsonDocument.Parse(Text(path), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
                return JsonSerializer.Serialize(document.RootElement, Indented);
            });
        }
        if (YamlFileTypes.IsYamlFile(path))
        {
            return () => Tree(path, () => services.GetRequiredService<IStructuredDocumentParser>().ParseYaml(Text(path))?.ToJsonString(Indented) ?? "null");
        }
        if (TomlFileTypes.IsTomlFile(path))
        {
            return () => Tree(path, () => services.GetRequiredService<IStructuredDocumentParser>().ParseToml(Text(path))?.ToJsonString(Indented) ?? "null");
        }
        if (OfxFileTypes.IsOfxFile(path))
        {
            var parsed = new Lazy<OfxDocument>(() => OfxDocumentReader.Read(Text(path)));
            return () => Task.FromResult<IReadOnlyList<FormatSection>>(
            [
                Section("Summary", () => OfxSummary(parsed.Value)),
                Section("Transactions", () => OfxTransactions(parsed.Value)),
            ]);
        }
        if (QifFileTypes.IsQifFile(path))
        {
            var parsed = new Lazy<QifDocument>(() => QifDocumentReader.Read(Text(path)));
            return () => Task.FromResult<IReadOnlyList<FormatSection>>(
            [
                Section("Summary", () => QifSummary(parsed.Value)),
                Section("Accounts", () => QifAccounts(parsed.Value)),
                Section("Transactions", () => QifTransactions(parsed.Value)),
            ]);
        }
        if (XmlFileTypes.IsXmlFile(path))
        {
            return () => Tree(path, () => services.GetRequiredService<IXmlDocumentParser>().Parse(Bytes(path)).ToString());
        }
        if (MarkdownFileTypes.IsMarkdownFile(path))
        {
            return () => Task.FromResult<IReadOnlyList<FormatSection>>(
            [
                Section("Rendered", () => Markdown(services.GetRequiredService<IMarkdownParser>().Parse(Text(path)))),
                Section("Source", () => Lines(Text(path))),
            ]);
        }
        if (DbfFileTypes.IsDbfFile(path))
        {
            return () =>
            {
                var document = services.GetRequiredService<IDbfDocumentParser>().Parse(Bytes(path));
                return Task.FromResult<IReadOnlyList<FormatSection>>(
                [
                    Section("Records", () => Table(document.Fields.Select(f => f.Name).ToList(), document.Rows)),
                    Section("Fields", () => Table(["Name", "Type", "Length", "Decimals"],
                        document.Fields.Select(f => new[] { f.Name, $"{f.Type}", $"{f.Length}", $"{f.DecimalCount}" }).ToList())),
                ]);
            };
        }
        if (ParquetFileTypes.IsParquetFile(path))
        {
            return () => Task.FromResult<IReadOnlyList<FormatSection>>(
            [
                new("Rows", async () =>
                {
                    var preview = await services.GetRequiredService<IParquetFileReader>().ReadPreviewAsync(path, MaxRows, MaxColumns, MaxCells, default);
                    return [.. Table(preview.Headers, preview.Rows), $"{preview.TotalRows} rows, {preview.TotalColumns} columns"];
                }),
            ]);
        }
        if (SqliteFileTypes.IsSqliteFile(path) && SqliteFileTypes.FileHasSqliteHeader(path))
        {
            return async () =>
            {
                var reader = services.GetRequiredService<ISqliteDatabaseReader>();
                var tables = await reader.QueryAsync(path, "SELECT name FROM sqlite_master WHERE type IN ('table','view') ORDER BY name", MaxRows, default);
                return [.. tables.Rows.Select(row => new FormatSection(row[0], async () =>
                {
                    var table = await reader.QueryAsync(path, $"SELECT * FROM \"{row[0].Replace("\"", "\"\"")}\"", MaxRows, default);
                    return Table(table.Headers, table.Rows);
                }))];
            };
        }
        if (HdfFileTypes.IsHdfFile(path))
        {
            return async () =>
            {
                var reader = services.GetRequiredService<IHdfFileReader>();
                var list = await reader.ListDatasetsAsync(path, 500, default);
                return [.. list.Datasets.Select(dataset => new FormatSection(dataset.Path, async () =>
                {
                    var slice = await reader.ReadSliceAsync(path, dataset.Path, new long[dataset.LeadingDimensions], MaxRows, MaxColumns, MaxCells, default);
                    return [$"{dataset.TypeName} [{string.Join(" × ", dataset.Shape)}]", .. Table(slice.Headers, slice.Rows)];
                }))];
            };
        }
        if (XpsFileTypes.IsXpsFile(path))
        {
            return () =>
            {
                var document = services.GetRequiredService<IXpsDocumentReader>().Read(Bytes(path));
                return Task.FromResult<IReadOnlyList<FormatSection>>(document.Error is { Length: > 0 } error
                    ? throw new InvalidDataException(error)
                    : [.. document.Pages.Select(page => Section($"Page {page.Number}", () => page.Lines))]);
            };
        }
        if (CertificateFileTypes.IsCertificateFile(path))
        {
            var reader = services.GetRequiredService<ICertificateReader>();
            var file = reader.ReadFile(path);
            if (file.Status != CertificateFileStatus.Ok)
            {
                return null;
            }
            var result = reader.Read(file.Bytes);
            // A file holding no certificate is left to the text viewer.
            return result.Certificates.Count == 0
                ? null
                : () => Task.FromResult<IReadOnlyList<FormatSection>>(
                    [.. result.Certificates.Select((certificate, i) => Section($"Certificate {i + 1}", () => Certificate(certificate)))]);
        }
        return IsExecutable(path)
            ? () => Task.FromResult(Executable(services, path))
            : null;
    }

    private static readonly JsonSerializerOptions Indented = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static FormatSection Section(string name, Func<IReadOnlyList<string>> lines) => new(name, () => Task.Run(lines));

    private static Task<IReadOnlyList<FormatSection>> One(string name, Func<IReadOnlyList<string>> lines) =>
        Task.FromResult<IReadOnlyList<FormatSection>>([Section(name, lines)]);

    private static Task<IReadOnlyList<FormatSection>> Tree(string path, Func<string> formatted) =>
        Task.FromResult<IReadOnlyList<FormatSection>>([Section("Formatted", () => Lines(formatted())), Section("Source", () => Lines(Text(path)))]);

    private static byte[] Bytes(string path) => new FileInfo(path).Length > MaxTextBytes
        ? throw new InvalidDataException($"The file is larger than {MaxTextBytes / (1024 * 1024)} MB.")
        : File.ReadAllBytes(path);

    private static string Text(string path)
    {
        using var reader = new StreamReader(new MemoryStream(Bytes(path)), Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return reader.ReadToEnd();
    }

    private static string[] Lines(string text) => text.ReplaceLineEndings("\n").Replace("\t", "    ").Split('\n');

    /// <summary>Columns padded to their widest cell, at most 30 characters.</summary>
    private static List<string> Table(IReadOnlyList<string> headers, IReadOnlyList<string[]> rows)
    {
        var shown = rows.Take(MaxRows).ToList();
        var columns = Math.Max(headers.Count, shown.Count == 0 ? 0 : shown.Max(row => row.Length));
        static string Cell(IReadOnlyList<string> row, int i) => i < row.Count ? (row[i] ?? string.Empty).ReplaceLineEndings(" ") : string.Empty;
        var widths = Enumerable.Range(0, columns)
            .Select(i => Math.Min(30, Math.Max(Cell(headers, i).Length, shown.Count == 0 ? 0 : shown.Max(row => Cell(row, i).Length))))
            .ToArray();
        string Line(IReadOnlyList<string> row) => string.Join(" │ ", widths.Select((width, i) =>
        {
            var cell = Cell(row, i);
            return cell.Length > width ? cell[..Math.Max(0, width - 1)] + "…" : cell.PadRight(width);
        }));
        List<string> lines = [Line(headers), string.Join("─┼─", widths.Select(width => new string('─', width))), .. shown.Select(Line)];
        if (rows.Count > MaxRows)
        {
            lines.Add($"Only the first {MaxRows} rows are shown.");
        }
        return lines;
    }

    private static List<string> Markdown(IReadOnlyList<MarkdownBlock> blocks)
    {
        List<string> lines = [];
        foreach (var block in blocks)
        {
            var text = string.Concat(block.Spans.Select(span => span.Text));
            switch (block.Kind)
            {
                case MarkdownBlockKind.Heading:
                    lines.AddRange([text.ToUpperInvariant(), new string(block.Level == 1 ? '═' : '─', text.Length), string.Empty]);
                    break;
                case MarkdownBlockKind.ListItem:
                    lines.Add($"{new string(' ', 2 * block.Level)}{(block.Marker is "-" or "*" or "+" or "" ? "•" : block.Marker)} {text}");
                    break;
                case MarkdownBlockKind.Quote:
                    lines.Add($"│ {text}");
                    break;
                case MarkdownBlockKind.Code:
                    lines.AddRange(Lines(text).Select(line => $"    {line}"));
                    lines.Add(string.Empty);
                    break;
                case MarkdownBlockKind.Rule:
                    lines.Add(new string('─', 40));
                    break;
                default:
                    lines.AddRange([text, string.Empty]);
                    break;
            }
        }
        return lines;
    }

    private static List<string> OfxSummary(OfxDocument document)
    {
        List<string> lines =
        [
            $"OFX {document.Version}",
            $"Institution: {document.Institution ?? "-"}{(document.InstitutionId is { Length: > 0 } id ? $" (FID {id})" : string.Empty)}",
            $"Statements: {document.Statements.Count}",
        ];
        foreach ((OfxStatement statement, int number) in document.Statements.Select((s, i) => (s, i + 1)))
        {
            lines.Add(string.Empty);
            lines.Add($"{number}. {statement.Kind} account {statement.AccountId}{(statement.AccountType is null ? string.Empty : $" ({statement.AccountType})")}");
            lines.Add($"   Bank: {statement.BankId ?? "-"}   Currency: {(statement.Currency.Length > 0 ? statement.Currency : "-")}");
            lines.Add($"   Period: {Day(statement.Start)} to {Day(statement.End)}");
            lines.Add($"   Ledger balance: {Amount(statement.LedgerBalance)} as of {Day(statement.LedgerBalanceDate)}");
            lines.Add($"   Available balance: {Amount(statement.AvailableBalance)}");
            lines.Add($"   Transactions: {statement.Transactions.Count}");
        }
        return lines;
    }

    private static List<string> OfxTransactions(OfxDocument document)
    {
        var rows = document.Statements.SelectMany(statement => statement.Transactions.Select(t => new[]
        {
            statement.AccountId,
            Day(t.Posted),
            t.Type,
            Amount(t.Amount),
            t.Name ?? string.Empty,
            t.Memo ?? string.Empty,
            t.CheckNumber is { Length: > 0 } check ? $"#{check}" : t.Id ?? string.Empty,
        })).ToList();
        return rows.Count == 0 ? ["No transactions in this file."] : Table(["Account", "Date", "Type", "Amount", "Name", "Memo", "Number or ID"], rows);
    }

    private static List<string> QifSummary(QifDocument document)
    {
        List<string> lines =
        [
            $"QIF file: {document.Sections.Count} sections",
            $"Transactions: {document.Sections.Where(s => s.IsTransactionList).Sum(s => s.Records.Count)}",
            string.Empty,
        ];
        lines.AddRange(document.Sections.Select(section => $"{(section.Header.Length > 0 ? $"!{section.Header}" : "(no header)")}: {section.Records.Count} records"));
        return lines;
    }

    private static List<string> QifAccounts(QifDocument document)
    {
        var rows = document.Sections.Where(s => s.Header.Equals("Account", StringComparison.OrdinalIgnoreCase))
            .SelectMany(s => s.Records)
            .Select(r => new[] { r.First('N') ?? string.Empty, r.First('T') ?? string.Empty, r.First('D') ?? string.Empty })
            .ToList();
        return rows.Count == 0 ? ["No accounts in this file."] : Table(["Name", "Type", "Description"], rows);
    }

    private static List<string> QifTransactions(QifDocument document)
    {
        var rows = document.Sections.Where(s => s.IsTransactionList).SelectMany(section => section.Records.Select(r =>
        {
            int splits = r.All('S').Count();
            return new[]
            {
                section.Type,
                r.First('D') ?? string.Empty,
                r.First('T') ?? r.First('U') ?? string.Empty,
                r.First('P') ?? r.First('Y') ?? string.Empty,
                splits > 0 ? $"{splits} splits" : r.First('L') ?? string.Empty,
                r.First('M') ?? string.Empty,
                section.Type.Equals("Invst", StringComparison.OrdinalIgnoreCase) ? string.Empty : r.First('N') ?? string.Empty,
                r.First('C') ?? string.Empty,
            };
        })).ToList();
        return rows.Count == 0 ? ["No transactions in this file."] : Table(["Type", "Date", "Amount", "Payee", "Category", "Memo", "Number", "Cleared"], rows);
    }

    private static string Day(DateOnly? day) => day?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "-";

    private static string Amount(decimal? amount) => amount?.ToString("0.00", CultureInfo.InvariantCulture) ?? "-";

    private static string[] Certificate(CertificateInfo c) =>
    [
        $"Subject:      {c.Subject}",
        $"Issuer:       {c.Issuer}",
        $"Serial:       {c.SerialNumber}",
        $"Valid from:   {c.NotBefore:u}",
        $"Valid to:     {c.NotAfter:u}",
        $"Standing:     {c.ValidityAt(DateTimeOffset.UtcNow)}",
        $"Signature:    {c.SignatureAlgorithm}",
        $"Public key:   {c.PublicKeyAlgorithm} {c.KeySize} bits",
        $"Names:        {string.Join(", ", c.SubjectAlternativeNames)}",
        $"Authority:    {(c.IsCertificateAuthority ? "yes" : "no")}",
        $"Key usage:    {string.Join(", ", c.KeyUsages.Concat(c.EnhancedKeyUsages))}",
        $"SHA-256:      {c.Sha256Fingerprint}",
        $"SHA-1:        {c.Sha1Fingerprint}",
        $"Self-issued:  {(c.SelfIssued ? "yes" : "no")}",
    ];

    /// <summary>A PE, ELF or Mach-O file, told by its first bytes.</summary>
    private static bool IsExecutable(string path)
    {
        var head = new byte[4];
        using var stream = File.OpenRead(path);
        if (stream.ReadAtLeast(head, head.Length, throwOnEndOfStream: false) < head.Length)
        {
            return false;
        }
        return head is [0x4D, 0x5A, _, _] or [0x7F, 0x45, 0x4C, 0x46] or [0xCF or 0xCE, 0xFA, 0xED, 0xFE] or [0xFE, 0xED, 0xFA, 0xCF or 0xCE];
    }

    private static IReadOnlyList<FormatSection> Executable(IServiceProvider services, string path)
    {
        var report = services.GetRequiredService<IExecutableAnalyzer>().Analyze(path, default);
        return
        [
            Section("Summary", () =>
            [
                $"Format:       {report.FormatName}",
                $"Architecture: {report.Architecture}",
                $"Kind:         {report.Kind}",
                $"Size:         {report.FileSize:N0} bytes",
                $"Entry point:  {report.EntryPoint}",
                $".NET:         {(report.Managed ? "yes" : "no")}",
                $"Signed:       {(report.Signed ? "yes" : "no")}",
                $"Hardening:    {string.Join(", ", report.Hardening.Select(flag => $"{flag.Name} {(flag.Enabled is { } on ? on ? "on" : "off" : "unknown")}"))}",
                .. report.Hints.Select(hint => $"Note:         {hint.Kind} {hint.Argument}"),
            ]),
            Section("Sections", () => Table(["Name", "Size", "Entropy", "X", "W"],
                report.Sections.Select(s => new[] { s.Name, $"{s.Size}", $"{s.Entropy:0.00}", s.Executable ? "x" : "", s.Writable ? "w" : "" }).ToList())),
            Section("Imports", () => Table(["Library", "Functions"], report.Imports.Select(i => new[] { i.Library, $"{i.Functions}" }).ToList())),
            Section("Exports", () => report.Exports),
        ];
    }
}
