namespace iTerminal.Application.Services.RuntimeDependencies;

/// <summary>The bytes of a download received so far; <paramref name="Total"/> is null when the size is not known.</summary>
public readonly record struct TransferProgress(long Received, long? Total);

/// <summary>One published release: its tag and the files it carries.</summary>
public sealed record GitHubRelease(string Tag, IReadOnlyList<GitHubAsset> Assets);

/// <param name="Sha256">The SHA-256 of the file as GitHub records it, lower-case hex; null when GitHub has none.</param>
public sealed record GitHubAsset(string Name, string DownloadUrl, long Size, string? Sha256);
