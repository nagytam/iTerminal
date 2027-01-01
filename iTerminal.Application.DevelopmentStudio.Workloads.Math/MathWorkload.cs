using iTerminal.Application.DevelopmentStudio.Workloads;
using iTerminal.Application.DevelopmentStudio.Workloads.Model;
using iTerminal.Application.DevelopmentStudio.Workloads.Services;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Math;

/// <summary>
/// The Math toolchain. A math script is evaluated by the interactive session, not built or run as a process, so the toolchain
/// offers none of the build, run, test, clean or debug commands; the Math studio is its runner.
/// </summary>
public sealed class MathToolchain : IDevelopmentToolchain
{
    public DevelopmentLanguage Language => DevelopmentLanguage.Math;

    public ProcessCommand? Build(DevelopmentProject project) => null;

    public ProcessCommand? Run(DevelopmentProject project) => null;

    public ProcessCommand? Test(DevelopmentProject project) => null;

    public ProcessCommand? Clean(DevelopmentProject project) => null;

    public IReadOnlyList<string> CacheFolders(DevelopmentProject project) => [];

    public DebugPlan? PlanDebug(DevelopmentProject project, string? builtAssembly, bool debugTests) => null;
}

/// <summary>The Math workload: Wolfram Language (<c>.wl</c>) and Octave (<c>.m</c>) scripts, evaluated in the Math studio.</summary>
public sealed class MathWorkload : IDevelopmentWorkload
{
    public DevelopmentLanguage Language => DevelopmentLanguage.Math;

    public string Label => "Math";

    public IDevelopmentToolchain CreateToolchain(WorkloadSettings settings) => new MathToolchain();
}
