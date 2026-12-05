namespace iTerminal.Application.Extensions;

/// <summary>
/// A service that a feature outside iTerminal.Presentation asks the start-up to build on its own thread, as the slowest singletons
/// are built. The service must be registered with the container; the contribution only names its type.
/// </summary>
public interface IStartupWarmUpContribution
{
    Type ServiceType { get; }
}
