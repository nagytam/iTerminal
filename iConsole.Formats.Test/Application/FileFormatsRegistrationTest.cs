using iConsole.Certificates;
using iConsole.Csv;
using iConsole.Dbf;
using iConsole.Formats.Application;
using iConsole.Har;
using iConsole.Hdf;
using iConsole.Json;
using iConsole.Sqlite;
using iConsole.Markdown;
using iConsole.Xml;
using iConsole.Xps;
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
