using iTerminal.Application.Formats.Certificates;
using iTerminal.Application.Formats.Csv;
using iTerminal.Application.Formats.Dbf;
using iTerminal.Application.Formats.Executables;
using iTerminal.Application.Formats.Har;
using iTerminal.Application.Formats.Hdf;
using iTerminal.Application.Formats.Json;
using iTerminal.Application.Formats.Markdown;
using iTerminal.Application.Formats.Parquet;
using iConsole.Services;
using iTerminal.Application.Formats.Services;
using iTerminal.Application.Formats.Services.Disassembly;
using iTerminal.Application.Formats.Sqlite;
using iConsole.Structured;
using iTerminal.Application.Formats.Xml;
using iTerminal.Application.Formats.Xps;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Application.Formats.Application;

public static class FileFormatsServiceCollectionExtension
{
    /// <summary>
    /// Registers the file-format services that the viewers and the editor resolve through their interfaces: the
    /// file-to-text converter, the YAML and TOML parser, the executable disassembler and analyzer, the parsers and readers
    /// behind the certificate, CSV, HAR, JSON, XML, XPS and Markdown viewers, and the read-only readers behind the Parquet,
    /// HDF5 and SQLite viewers. The composition root calls it; iConsole itself does not know these implementations.
    /// </summary>
    public static IServiceCollection AddFileFormats(this IServiceCollection services)
    {
        services.AddSingleton<IFileToTextConverterService, FileToTextConverterService>();
        services.AddSingleton<IStructuredDocumentParser, StructuredDocumentParser>();
        // The readers and parsers behind the viewers. They hold no state, so one instance serves every viewer.
        services.AddSingleton<ICertificateReader, CertificateReader>();
        services.AddSingleton<ICsvDocumentParser, CsvDocumentParser>();
        services.AddSingleton<IDbfDocumentParser, DbfDocumentParser>();
        services.AddSingleton<IHarDocumentParser, HarDocumentParser>();
        services.AddSingleton<IHarEntryDetailsBuilder, HarEntryDetailsBuilder>();
        services.AddSingleton<ITableExporter, TableExporter>();
        services.AddSingleton<IJsonTree, JsonTreeBuilder>();
        services.AddSingleton<IJsonValidator, JsonValidator>();
        services.AddSingleton<IXmlDocumentParser, XmlDocumentParser>();
        services.AddSingleton<IXmlValidator, XmlValidator>();
        services.AddSingleton<IXmlTreeBuilder, XmlTreeBuilder>();
        services.AddSingleton<IXmlQueryRunner, XmlQueryRunner>();
        services.AddSingleton<IXpsDocumentReader, XpsDocumentReader>();
        services.AddSingleton<XpsTextReader>();
        services.AddSingleton<IMarkdownParser, MarkdownParser>();
        services.AddSingleton<IExecutableDisassembler, ExecutableDisassembler>();
        // The viewers and the analysis view read a file through these readers; they hold no state, so each use gets a new one.
        services.AddTransient<IExecutableAnalyzer, ExecutableAnalyzer>();
        services.AddTransient<IHdfFileReader, Hdf5FileReader>();
        services.AddTransient<IParquetFileReader, ParquetFileReader>();
        services.AddTransient<ISqliteDatabaseReader, SqliteDatabaseReader>();
        services.AddSingleton<ISqlQueryArrayFactory, SqlQueryArrayFactory>();
        services.AddSingleton<IHdfGridArrayFactory, HdfGridArrayFactory>();
        return services;
    }
}
