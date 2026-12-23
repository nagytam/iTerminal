using System.Text.Json;
using iTerminal.Application.AI;
using iTerminal.Application.Services;
using Microsoft.Extensions.AI;

namespace iTerminal.Infrastructure.AI;

/// <summary>
/// The active AI model: the choice is stored in the settings under <see cref="SettingsKey"/> and applied at start-up, and
/// activating another one rebuilds the chat client through <paramref name="createClient"/> and swaps it in.
/// </summary>
public sealed class AiModelSelection : IAiModelSelection
{
    /// <summary>The settings key of the chosen model. Not a reserved <c>__</c> key: it is an ordinary setting.</summary>
    public const string SettingsKey = "AI.ActiveModel";

    private readonly AiOptions _baseOptions;
    private readonly ISettingsService _settings;
    private readonly SwitchableChatClient _client;
    private readonly Func<AiModelChoice, IChatClient> _createClient;
    private readonly object _gate = new();
    private AiModelChoice _active;
    private AiOptions _effective;

    public AiModelSelection(AiOptions baseOptions, ISettingsService settings, SwitchableChatClient client, Func<AiModelChoice, IChatClient> createClient)
    {
        _baseOptions = baseOptions ?? throw new ArgumentNullException(nameof(baseOptions));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _createClient = createClient ?? throw new ArgumentNullException(nameof(createClient));
        _active = InitialChoice(baseOptions, settings);
        _effective = _active.ApplyTo(baseOptions);
    }

    /// <summary>The choice in effect at start-up: the one kept in the settings, or the configured one when none is kept.</summary>
    public static AiModelChoice InitialChoice(AiOptions options, ISettingsService settings) =>
        Restore(settings) ?? DefaultChoice(options);

    /// <summary>The choice the configuration names, used until the person picks another.</summary>
    public static AiModelChoice DefaultChoice(AiOptions options)
    {
        // On a Mac the chat starts with an MLX model: the configured Ollama provider is the default everywhere else.
        if (options.Provider == AiProvider.Ollama && OperatingSystem.IsMacOS())
        {
            return new AiModelChoice(LocalAiSources.Mlx, AiProvider.OpenAI, LocalAiSources.MlxBaseUrlWithVersion, LocalAiSources.DefaultMlxModel, string.Empty);
        }

        bool ollama = options.Provider == AiProvider.Ollama;
        return new AiModelChoice(
            ollama ? "Ollama" : "API",
            options.Provider,
            options.ApiBaseUrl,
            options.ModelId,
            options.ApiKeyEnvVar);
    }

    public AiModelChoice Active
    {
        get { lock (_gate) return _active; }
    }

    public AiOptions EffectiveOptions
    {
        get { lock (_gate) return _effective; }
    }

    public void Activate(AiModelChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);
        AiOptions effective = choice.ApplyTo(_baseOptions);
        _client.Replace(_createClient(choice));
        lock (_gate)
        {
            _active = choice;
            _effective = effective;
        }

        _settings.Set(SettingsKey, JsonSerializer.Serialize(choice));
        _settings.Write();
    }

    private static AiModelChoice? Restore(ISettingsService settings)
    {
        string? stored = settings.Get(SettingsKey);
        if (string.IsNullOrWhiteSpace(stored))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<AiModelChoice>(stored) is { } choice && choice.ModelId.Length > 0 ? choice : null;
        }
        catch (JsonException)
        {
            // A damaged value is ignored, not fatal: the configured model is used.
            return null;
        }
    }
}
