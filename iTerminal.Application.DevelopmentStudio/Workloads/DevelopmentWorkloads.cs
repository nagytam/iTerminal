using iTerminal.Application.DevelopmentStudio.Workloads.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Services;
using iTerminal.Application.DevelopmentStudio.Workloads.DotNet;
using iTerminal.Application.DevelopmentStudio.Workloads.Java;
using iTerminal.Application.DevelopmentStudio.Workloads.Python;
using iTerminal.Application.DevelopmentStudio.Workloads.PowerShell;
using iTerminal.Application.DevelopmentStudio.Workloads.Rust;
using iTerminal.Application.DevelopmentStudio.Workloads.Sql;
using iTerminal.Application.DevelopmentStudio.Workloads.Math;

namespace iTerminal.Application.DevelopmentStudio.Workloads;

/// <summary>The workload of each language, looked up by the item's language.</summary>
public sealed class DevelopmentWorkloads
{
    private readonly Dictionary<DevelopmentLanguage, IDevelopmentWorkload> _byLanguage;

    public DevelopmentWorkloads()
        : this([new DotNetWorkload(), new PythonWorkload(), new PowerShellWorkload(), new JavaWorkload(), new RustWorkload(), new SqlWorkload(), new MathWorkload()])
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
