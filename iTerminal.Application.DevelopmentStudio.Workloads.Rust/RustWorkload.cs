using iTerminal.Application.DevelopmentStudio.Model;
using iTerminal.Application.DevelopmentStudio.Services;
using iTerminal.Application.DevelopmentStudio.Workloads;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Rust;

/// <summary>The Rust workload: cargo for the Cargo packages, rustc for single files, and lldb-dap for debugging.</summary>
public sealed class RustWorkload : IDevelopmentWorkload
{
    public DevelopmentLanguage Language => DevelopmentLanguage.Rust;

    public string Label => "Rust";

    public IDevelopmentToolchain CreateToolchain(WorkloadSettings settings) =>
        new RustToolchain { Release = settings.Configuration == BuildConfiguration.Release };
}
