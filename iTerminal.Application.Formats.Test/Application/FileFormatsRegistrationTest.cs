using iTerminal.Application.Formats.Certificates;
using iTerminal.Application.Formats.Csv;
using iTerminal.Application.Formats.Dbf;
using iTerminal.Application.Formats.Application;
using iTerminal.Application.Formats.Har;
using iTerminal.Application.Formats.Hdf;
using iTerminal.Application.Formats.Json;
using iTerminal.Application.Formats.Sqlite;
using iTerminal.Application.Formats.Markdown;
using iTerminal.Application.Formats.Xml;
using iTerminal.Application.Formats.Xps;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace iTerminal.Application.Formats.Test.Application;

[TestClass]
public class FileFormatsRegistrationTest
{
    [TestMethod]
    [Timeout(60_000)]
    public void AddFileFormatsRegistersEveryParserTheViewersTakeThroughAnInterface()
    {
        ServiceCollection services = new();
        services.AddFileFormats();
        using ServiceProvider provider = services.BuildServiceProvider(validateScopes: true);

        Type[] interfaces =
        [
            typeof(ICertificateReader), typeof(ICsvDocumentParser), typeof(IDbfDocumentParser), typeof(IHarDocumentParser), typeof(IJsonValidator),
            typeof(IXmlDocumentParser), typeof(IXmlValidator), typeof(IXpsDocumentReader), typeof(IMarkdownParser),
            typeof(IHarEntryDetailsBuilder), typeof(ITableExporter), typeof(IJsonTree), typeof(IXmlTreeBuilder), typeof(IXmlQueryRunner),
            typeof(ISqlQueryArrayFactory), typeof(IHdfGridArrayFactory),
        ];
        foreach (Type interfaceType in interfaces)
        {
            Assert.IsNotNull(provider.GetService(interfaceType), $"{interfaceType.Name} is not registered");
        }
    }
}
