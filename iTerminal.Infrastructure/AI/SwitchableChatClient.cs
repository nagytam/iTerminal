using Microsoft.Extensions.AI;

namespace iTerminal.Infrastructure.AI;

/// <summary>
/// The one chat client every AI feature holds. The model dialog swaps the client it forwards to when the person picks
/// another model, so the features do not have to be rebuilt. A request in flight keeps the client it started with.
/// </summary>
public sealed class SwitchableChatClient(IChatClient initial) : IChatClient
{
    private volatile IChatClient _current = initial ?? throw new ArgumentNullException(nameof(initial));

    /// <summary>The client requests go to now.</summary>
    public IChatClient Current => _current;

    /// <summary>Makes <paramref name="client"/> the one requests go to from now on.</summary>
    public void Replace(IChatClient client)
    {
        ArgumentNullException.ThrowIfNull(client);
        IChatClient previous = _current;
        _current = client;
        previous.Dispose();
    }

    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        _current.GetResponseAsync(messages, options, cancellationToken);

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        _current.GetStreamingResponseAsync(messages, options, cancellationToken);

    public object? GetService(Type serviceType, object? serviceKey = null) =>
        serviceType.IsInstanceOfType(this) ? this : _current.GetService(serviceType, serviceKey);

    public void Dispose() => _current.Dispose();
}
