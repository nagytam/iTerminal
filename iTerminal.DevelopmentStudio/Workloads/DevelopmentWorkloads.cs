using iTerminal.DevelopmentStudio.Model;
using iTerminal.DevelopmentStudio.Services;
using iTerminal.DevelopmentStudio.Workloads.DotNet;
using iTerminal.DevelopmentStudio.Workloads.Java;
using iTerminal.DevelopmentStudio.Workloads.Python;
using iTerminal.DevelopmentStudio.Workloads.PowerShell;
using iTerminal.DevelopmentStudio.Workloads.Rust;

namespace iTerminal.DevelopmentStudio.Workloads;

/// <summary>The workload of each language, looked up by the item's language.</summary>
public sealed class DevelopmentWorkloads
{
    private readonly Dictionary<DevelopmentLanguage, IDevelopmentWorkload> _byLanguage;

    public DevelopmentWorkloads()
        : this([new DotNetWorkload(), new PythonWorkload(), new PowerShellWorkload(), new JavaWorkload(), new RustWorkload()])
    {
    }

    public DevelopmentWorkloads(IEnumerable<IDevelopmentWorkload> workloads)
    {
        _byLanguage = workloads.ToDictionary(workload => workload.Language);
    }

    public IDevelopmentWorkload For(DevelopmentLanguage language) => _byLanguage[language];

    public IDevelopmentWorkload For(DevelopmentProject project) => For(project.Language);

    /// <summary>The toolchain of an item, made with the given choices (the defaults when none are given).</summary>
    public IDevelopmentToolchain ToolchainFor(DevelopmentProject project, WorkloadSettings? settings = null) =>
        For(project).CreateToolchain(settings ?? WorkloadSettings.Default);
}
