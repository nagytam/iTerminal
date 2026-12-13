using System.Reflection;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>The About box: the product name and the version of this build.</summary>
public sealed class AboutModel
{
    public string Product => "iTerminal (XAML)";

    public string Version => "Version " + (Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "unknown");
}
