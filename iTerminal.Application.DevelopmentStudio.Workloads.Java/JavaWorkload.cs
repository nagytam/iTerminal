using iTerminal.Application.DevelopmentStudio.Model;
using iTerminal.Application.DevelopmentStudio.Services;
using iTerminal.Application.DevelopmentStudio.Workloads;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Java;

/// <summary>The Java workload: Maven, Gradle or <c>javac</c>, and the JDK the studio chose.</summary>
public sealed class JavaWorkload : IDevelopmentWorkload
{
    public DevelopmentLanguage Language => DevelopmentLanguage.Java;

    public string Label => "Java";

    public IDevelopmentToolchain CreateToolchain(WorkloadSettings settings) => new JavaToolchain { JavaHome = settings.JavaHome };
}
