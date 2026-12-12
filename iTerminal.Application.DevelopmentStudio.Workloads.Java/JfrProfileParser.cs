using System.Text.Json;
using System.Text.Json.Nodes;
using iTerminal.Application.DevelopmentStudio.Workloads.Model;

namespace iTerminal.Application.DevelopmentStudio.Workloads.Java;

/// <summary>
/// The profile of a Java run, from the flight recorder the JDK ships with. <c>jfr print --json --events jdk.ExecutionSample</c>
/// prints the recording's samples, and this counts them: a sample's top frame is the function that held the thread, and every
/// function on a sample's stack counts once toward its cumulative time. <see cref="ProfileEntry.Calls"/> is the number of samples
/// that caught the function on top of the stack, since the recorder does not count calls.
/// </summary>
public static class JfrProfileParser
{
    /// <summary>The number of functions the profile lists, by cumulative time.</summary>
    public const int TopCount = 40;

    /// <summary>The stack depth the summary asks for, so a function near the bottom of a stack still counts toward its callers.</summary>
    public const int StackDepth = 64;

    /// <summary>The time between two samples of one thread under the <c>profile</c> settings (every 10 ms).</summary>
    public const double SampleSeconds = 0.010;

    /// <summary>Parses the summary output. A line set that is not one JSON document gives no functions.</summary>
    public static IReadOnlyList<ProfileEntry> Parse(IEnumerable<string> lines)
    {
        JsonNode? root;
        try
        {
            root = JsonNode.Parse(string.Join('\n', lines));
        }
        catch (JsonException)
        {
            return [];
        }

        if (root?["recording"]?["events"] is not JsonArray events) return [];

        var onTop = new Dictionary<string, long>(StringComparer.Ordinal);
        var onStack = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (JsonNode? node in events)
        {
            if (Text(node?["type"]) != "jdk.ExecutionSample") continue;
            if (node?["values"]?["stackTrace"]?["frames"] is not JsonArray frames) continue;

            var counted = new HashSet<string>(StringComparer.Ordinal);
            bool top = true;
            foreach (JsonNode? frame in frames)
            {
                string? function = FunctionOf(frame);
                if (function is null) continue;
                if (top)
                {
                    onTop[function] = onTop.GetValueOrDefault(function) + 1;
                    top = false;
                }

                if (counted.Add(function)) onStack[function] = onStack.GetValueOrDefault(function) + 1;
            }
        }

        return onStack
            .OrderByDescending(pair => pair.Value)
            .ThenBy(pair => pair.Key, StringComparer.Ordinal)
            .Take(TopCount)
            .Select(pair =>
            {
                long own = onTop.GetValueOrDefault(pair.Key);
                return new ProfileEntry(own, own * SampleSeconds, pair.Value * SampleSeconds, pair.Key);
            })
            .ToList();
    }

    /// <summary>The function of a frame as <c>app.Busy.work</c>: its class's name with dots, then the method's name.</summary>
    private static string? FunctionOf(JsonNode? frame)
    {
        JsonNode? method = frame?["method"];
        string? type = Text(method?["type"]?["name"]);
        string? name = Text(method?["name"]);
        return type is null || name is null ? null : type.Replace('/', '.') + "." + name;
    }

    private static string? Text(JsonNode? node) => node is JsonValue value && value.TryGetValue(out string? text) ? text : null;
}
