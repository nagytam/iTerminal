using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using iTerminal.Application.AI;
#pragma warning disable S1075 // iTerminal's own URLs (not file-system paths) use '/' on every platform.

namespace iTerminal.Infrastructure.AI;

/// <summary>
/// A llama.cpp router (<c>llama-server --models-dir</c>) at one address: whether one answers, starting one from an installed
/// program when nothing does, loading and unloading its models, and stopping the one this object started. A router that was
/// already there is used as it is and never stopped. Another program on the port is reported as taken, not used.
/// </summary>
public sealed class LlamaCppServer : ILlamaCppServer, IDisposable
{
    internal static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(3);
    internal static readonly TimeSpan StartupTimeout = TimeSpan.FromSeconds(60);
    internal static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(500);
    // Shutdown gives a job five seconds, so the wait for the killed process is kept well inside that.
    private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(3);
    private const int MaxRecentLines = 20;

    private readonly HttpClient _http;
    private readonly Uri _baseUrl;
    private readonly Uri _address;
    private readonly SemaphoreSlim _startGate = new(1, 1);
    private readonly object _gate = new();
    private readonly Queue<string> _recent = new();
    private Process? _started;
    private int _users;
    private string? _startedBinary;
    private string? _startedModels;

    public LlamaCppServer(Uri baseUrl, HttpClient? httpClient = null)
    {
        ArgumentNullException.ThrowIfNull(baseUrl);
        _baseUrl = baseUrl;
        _address = new Uri(baseUrl.GetLeftPart(UriPartial.Authority) + "/");
        // Downloads and loads take minutes; each probe carries its own short timeout.
        _http = httpClient ?? new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
    }

    public string Address => _address.GetLeftPart(UriPartial.Authority);

    public string BaseUrl => _baseUrl.ToString();

    /// <summary>True when the address is this computer (a loopback host): a server is started only there.</summary>
    public bool IsLocal => _baseUrl.IsLoopback;

    public bool StartedByUs
    {
        get
        {
            lock (_gate)
            {
                return _started is { HasExited: false };
            }
        }
    }

    public bool InUse
    {
        get
        {
            lock (_gate)
            {
                return _users > 0;
            }
        }
    }

    public IDisposable Use()
    {
        lock (_gate)
        {
            _users++;
        }

        return new Lease(this);
    }

    private void Release()
    {
        lock (_gate)
        {
            _users--;
        }
    }

    private sealed class Lease(LlamaCppServer server) : IDisposable
    {
        private int _released;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _released, 1) == 0)
            {
                server.Release();
            }
        }
    }

    /// <summary>The router's models, or null when no llama.cpp router answers. A router is recognised by its answer, not by the port alone.</summary>
    public async Task<IReadOnlyList<LlamaCppRouterModel>?> GetModelsAsync(CancellationToken cancellationToken)
    {
        try
        {
            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(ProbeTimeout);
            using HttpResponseMessage response = await _http.GetAsync(new Uri(_address, "models"), timeout.Token);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(timeout.Token));
            if (!document.RootElement.TryGetProperty("data", out JsonElement data) || data.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            List<LlamaCppRouterModel> models = [];
            foreach (JsonElement item in data.EnumerateArray())
            {
                // An entry without an id is skipped; one without a status is listed as not loaded, so a router whose entries
                // carry less than this build's does is still recognised as a router.
                if (!item.TryGetProperty("id", out JsonElement id) || id.GetString() is not { Length: > 0 } name)
                {
                    continue;
                }

                bool loaded = item.TryGetProperty("status", out JsonElement status)
                    && status.TryGetProperty("value", out JsonElement value)
                    && string.Equals(value.GetString(), "loaded", StringComparison.Ordinal);
                models.Add(new LlamaCppRouterModel(name, loaded));
            }

            return models;
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or InvalidOperationException)
        {
            return null;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    public async Task<bool> EnsureRunningAsync(string binaryPath, string modelsDirectory, CancellationToken cancellationToken)
    {
        await _startGate.WaitAsync(cancellationToken);
        try
        {
            if (await GetModelsAsync(cancellationToken) is not null)
            {
                return false;
            }

            // A program this object started and still runs is starting or busy, not another program on the port.
            if (StartedByUs)
            {
                return false;
            }

            if (await AnswersAsync(cancellationToken))
            {
                // A llama.cpp server that is loading (or busy) answers its health route with a status, before its router is up.
                if (await IsLlamaCppHealthAsync(cancellationToken))
                {
                    throw new InvalidOperationException($"The llama.cpp server at {Address} is not ready yet; it is used once it answers.");
                }

                throw new InvalidOperationException($"Another program answers at {Address}, and it is not a llama.cpp server, so llama.cpp is not started there.");
            }

            if (!IsLocal)
            {
                throw new InvalidOperationException($"No llama.cpp server answers at {Address}, and that is not this computer, so it is not started here.");
            }

            lock (_gate)
            {
                _recent.Clear();
            }

            Process process = Start(binaryPath, modelsDirectory);
            Process? previous;
            lock (_gate)
            {
                // A process from an earlier run that has exited is disposed here, not left with its handles.
                previous = _started;
                _started = process;
                _startedBinary = binaryPath;
                _startedModels = modelsDirectory;
            }

            previous?.Dispose();

            DateTime deadline = DateTime.UtcNow + StartupTimeout;
            try
            {
                while (await GetModelsAsync(cancellationToken) is null)
                {
                    if (process.HasExited)
                    {
                        Stop();
                        throw new InvalidOperationException($"llama.cpp stopped while starting: {RecentOutput()}");
                    }

                    if (DateTime.UtcNow > deadline)
                    {
                        Stop();
                        throw new TimeoutException($"llama.cpp did not answer within {StartupTimeout.TotalSeconds:0} seconds.");
                    }

                    await Task.Delay(PollInterval, cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                // Cancelled while starting: the router it started is not left running without an owner.
                Stop();
                throw;
            }

            return true;
        }
        finally
        {
            _startGate.Release();
        }
    }

    public async Task LoadAsync(string model, CancellationToken cancellationToken) =>
        await PostModelAsync("models/load", model, tolerateNotRunning: false, cancellationToken);

    public async Task UnloadAsync(string model, CancellationToken cancellationToken) =>
        await PostModelAsync("models/unload", model, tolerateNotRunning: true, cancellationToken);

    public void Stop()
    {
        Process? process;
        lock (_gate)
        {
            process = _started;
            _started = null;
        }

        KillProcess(process);
    }

    public bool StopIfIdle()
    {
        Process? process;
        lock (_gate)
        {
            if (_users > 0)
            {
                return false;
            }

            process = _started;
            _started = null;
        }

        KillProcess(process);
        return true;
    }

    private static void KillProcess(Process? process)
    {
        if (process is null)
        {
            return;
        }

        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);

                // The port is free only once the process is gone: a restart probes it at once.
                process.WaitForExit(StopTimeout);
            }
        }
        catch (InvalidOperationException)
        {
            // It exited between the check and the kill.
        }
        finally
        {
            process.Dispose();
        }
    }

    public async Task RestartIfStartedAsync(CancellationToken cancellationToken)
    {
        string? binary;
        string? models;
        lock (_gate)
        {
            if (_started is null)
            {
                return;
            }

            binary = _startedBinary;
            models = _startedModels;
        }

        Stop();
        if (binary is not null && models is not null)
        {
            await EnsureRunningAsync(binary, models, cancellationToken);
        }
    }

    public void Dispose() => Stop();

    private async Task PostModelAsync(string path, string model, bool tolerateNotRunning, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _http.PostAsync(new Uri(_address, path), JsonContent.Create(new { model }), cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        string detail = await response.Content.ReadAsStringAsync(cancellationToken);
        if (tolerateNotRunning && (int)response.StatusCode == 400 && detail.Contains("not running", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        throw new InvalidOperationException($"llama.cpp refused {model}: {(int)response.StatusCode} {detail}".TrimEnd());
    }

    /// <summary>Whether the health route answers with a JSON object that has a status, as llama.cpp's does at every stage.</summary>
    private async Task<bool> IsLlamaCppHealthAsync(CancellationToken cancellationToken)
    {
        try
        {
            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(ProbeTimeout);
            using HttpResponseMessage response = await _http.GetAsync(new Uri(_address, "health"), timeout.Token);
            using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(timeout.Token));
            return document.RootElement.ValueKind == JsonValueKind.Object && document.RootElement.TryGetProperty("status", out _);
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or InvalidOperationException)
        {
            return false;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }

    /// <summary>Whether anything at all answers at the address, any status: the port is then taken.</summary>
    private async Task<bool> AnswersAsync(CancellationToken cancellationToken)
    {
        try
        {
            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(ProbeTimeout);
            using HttpResponseMessage _ = await _http.GetAsync(_address, timeout.Token);
            return true;
        }
        catch (HttpRequestException)
        {
            return false;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }

    private Process Start(string binaryPath, string modelsDirectory)
    {
        Directory.CreateDirectory(modelsDirectory);
        if (!OperatingSystem.IsWindows() && !OperatingSystem.IsLinux())
        {
            throw new PlatformNotSupportedException("llama.cpp is started on Windows and Linux only.");
        }

        var start = new ProcessStartInfo(binaryPath)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = Path.GetDirectoryName(binaryPath),
        };

        // The router ends with iTerminal, also after a crash: it is never left running on the port. Windows and Linux only,
        // and the check above has refused any other platform.
        if (OperatingSystem.IsWindows() || OperatingSystem.IsLinux())
        {
            start.KillOnParentExit = true;
        }

        start.ArgumentList.Add("--host");
        start.ArgumentList.Add("127.0.0.1");
        start.ArgumentList.Add("--port");
        start.ArgumentList.Add(_address.Port.ToString(System.Globalization.CultureInfo.InvariantCulture));
        start.ArgumentList.Add("--models-dir");
        start.ArgumentList.Add(modelsDirectory);
        start.ArgumentList.Add("--models-max");
        start.ArgumentList.Add("1");

        Process process = Process.Start(start)
            ?? throw new InvalidOperationException($"The llama.cpp program could not be started: {binaryPath}");

        // The server writes its log to both streams; they are read to the end so it never blocks on a full pipe.
        process.OutputDataReceived += (_, e) => Remember(e.Data);
        process.ErrorDataReceived += (_, e) => Remember(e.Data);
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        return process;
    }

    private void Remember(string? line)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return;
        }

        lock (_gate)
        {
            _recent.Enqueue(line.Trim());
            while (_recent.Count > MaxRecentLines)
            {
                _recent.Dequeue();
            }
        }
    }

    private string RecentOutput()
    {
        lock (_gate)
        {
            return _recent.Count == 0 ? "no output" : string.Join(" | ", _recent.TakeLast(3));
        }
    }
}
