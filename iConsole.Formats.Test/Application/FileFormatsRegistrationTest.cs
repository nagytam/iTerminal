using iConsole.Formats.Certificates;
using iConsole.Formats.Csv;
using iConsole.Formats.Dbf;
using iConsole.Formats.Application;
using iConsole.Formats.Har;
using iConsole.Formats.Hdf;
using iConsole.Formats.Json;
using iConsole.Formats.Sqlite;
using iConsole.Formats.Markdown;
using iConsole.Formats.Xml;
using iConsole.Formats.Xps;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace iConsole.Formats.Test.Application;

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
