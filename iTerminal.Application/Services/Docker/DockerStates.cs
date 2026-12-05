namespace iTerminal.Application.Services.Docker;

/// <summary>How a container's state reads in a listing row.</summary>
public static class DockerStates
{
    /// <summary>Six characters, the width of the size column.</summary>
    public static string ShortState(string state) => state switch
    {
        "running" => "Up",
        "exited" => "Exited",
        "paused" => "Paused",
        "created" => "New",
        "restarting" => "Restrt",
        "dead" => "Dead",
        _ => state.Length > 6 ? state[..6] : state,
    };
}
