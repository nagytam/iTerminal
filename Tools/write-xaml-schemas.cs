#:project ../iConsole.Xaml/iConsole.Xaml.csproj
#:property PublishAot=false

// Writes the XSD schemas and catalog.xml that give Visual Studio's XML editor completion for iConsole markup, for the controls of iConsole,
// iConsole.Xaml and the application assemblies named on the command line (their own controls, such as a XamlPanel-based FilePanel).
//
//   dotnet run Tools/write-xaml-schemas.cs -- <output folder> [application.dll ...]
//   dotnet build iTerminal.Presentation.Xaml/iTerminal.Presentation.Xaml.csproj
//   dotnet run Tools/write-xaml-schemas.cs -- iTerminal.Presentation.Xaml/Schemas iTerminal.Presentation.Xaml/bin/Debug/net11.0/iTerminal.Presentation.Xaml.dll
//
// A file whose content has not changed is left untouched. See Documentation/architecture/xaml.md.
using System.Reflection;
using iConsole.Controls;
using iConsole.Xaml;

if (args.Length < 1)
{
    Console.Error.WriteLine("Usage: dotnet run Tools/write-xaml-schemas.cs -- <output folder> [application.dll ...]");
    return 1;
}

var folders = args.Skip(1).Select(a => Path.GetDirectoryName(Path.GetFullPath(a))!).Distinct().ToList();
// An application assembly's own references (iTerminal.Application, ...) load from its bin folder; iConsole is the one this tool runs with.
AppDomain.CurrentDomain.AssemblyResolve += (_, e) =>
{
    var name = new AssemblyName(e.Name).Name + ".dll";
    return folders.Select(f => Path.Combine(f, name)).Where(File.Exists).Select(Assembly.LoadFrom).FirstOrDefault();
};

var assemblies = new List<Assembly> { typeof(Control).Assembly, typeof(XamlScreen).Assembly };
assemblies.AddRange(args.Skip(1).Select(a => Assembly.LoadFrom(Path.GetFullPath(a))));
foreach (var path in XamlSchemaWriter.WriteTo(args[0], assemblies))
{
    Console.WriteLine("Wrote " + path);
}
return 0;
