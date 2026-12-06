using System.Net.Http.Headers;
using System.Text.Json;
using iTerminal.Application.AI;

namespace iTerminal.Infrastructure.AI;

/// <summary>
/// A remote OpenAI-compatible endpoint as a model source: it answers when its <c>/models</c> list reads, and its models are
/// the ids that list names. Downloading, deleting, loading and unloading are local operations, so they throw here.
/// </summary>
public sealed class OpenAiModelSource(string name, string baseUrl, string apiKeyEnvVar, Func<string?> apiKey, HttpClient http) : IAiModelSource
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    public string Name { get; } = name;

    public string BaseUrl { get; } = baseUrl;

    public string ApiKeyEnvVar { get; } = apiKeyEnvVar;

    public string Address => BaseUrl;

    public AiProvider Provider => AiProvider.OpenAI;

    public bool CanManageModels => false;

    public IReadOnlyList<string> SuggestedModels => [];

    public async Task<AiModelSourceStatus> GetStatusAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(Timeout);
            using HttpResponseMessage response = await GetModelsAsync(timeout.Token);
            return new AiModelSourceStatus(response.IsSuccessStatusCode, null);
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return new AiModelSourceStatus(false, null);
        }
    }

    public async Task<IReadOnlyList<AiLocalModel>> ListModelsAsync(CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await GetModelsAsync(cancellationToken);
        response.EnsureSuccessStatusCode();
        using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));

        List<AiLocalModel> models = [];
        if (document.RootElement.TryGetProperty("data", out JsonElement data) && data.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement item in data.EnumerateArray())
            {
                if (item.TryGetProperty("id", out JsonElement id) && id.GetString() is { Length: > 0 } text)
                {
                    models.Add(new AiLocalModel(text, 0, false));
                }
            }
        }

        return models;
    }

    public Task PullModelAsync(string model, IProgress<string>? progress, CancellationToken cancellationToken) => throw NotManaged();

    public Task DeleteModelAsync(string model, CancellationToken cancellationToken) => throw NotManaged();

    public Task LoadModelAsync(string model, CancellationToken cancellationToken) => throw NotManaged();

    public Task UnloadModelAsync(string model, CancellationToken cancellationToken) => throw NotManaged();

    private InvalidOperationException NotManaged() =>
        new($"{Name} is a remote source: its models are not downloaded, deleted or loaded from iTerminal.");

    private Task<HttpResponseMessage> GetModelsAsync(CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, BaseUrl.TrimEnd('/') + "/models");
        string? key = apiKey();
        if (!string.IsNullOrEmpty(key))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        }

        return http.SendAsync(request, cancellationToken);
    }
}
