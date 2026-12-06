namespace iTerminal.Infrastructure.AI;

/// <summary>
/// One GGUF model the llama.cpp source offers. The file is pinned to a commit of its Hugging Face repository (never
/// <c>main</c>) and accepted only with the size and SHA-256 recorded here, as <c>VerifiedDownload</c> checks them.
/// The model is kept as <c>&lt;Id&gt;.gguf</c>, so the router's model id is the <see cref="Id"/>.
/// </summary>
public sealed record LlamaCppModel(string Id, string Repository, string Commit, string SourceFile, long Size, string Sha256, string Licence)
{
    /// <summary>The file name the model is kept under in the models folder.</summary>
    public string FileName => Id + ".gguf";

    /// <summary>The pinned download address.</summary>
    public string Address => $"https://huggingface.co/{Repository}/resolve/{Commit}/{SourceFile}";
}

/// <summary>The GGUF models the llama.cpp source lists in the AI model dialog. Checked against their repositories when added.</summary>
public static class LlamaCppModelCatalog
{
    public static IReadOnlyList<LlamaCppModel> Models { get; } =
    [
        new("qwen2.5-0.5b-instruct-q4_k_m", "Qwen/Qwen2.5-0.5B-Instruct-GGUF", "9217f5db79a29953eb74d5343926648285ec7e67", "qwen2.5-0.5b-instruct-q4_k_m.gguf", 491400032, "74a4da8c9fdbcd15bd1f6d01d621410d31c6fc00986f5eb687824e7b93d7a9db", "Apache-2.0"),
        new("qwen3-0.6b-q8_0", "Qwen/Qwen3-0.6B-GGUF", "23749fefcc72300e3a2ad315e1317431b06b590a", "Qwen3-0.6B-Q8_0.gguf", 639446688, "9465e63a22add5354d9bb4b99e90117043c7124007664907259bd16d043bb031", "Apache-2.0"),
        new("gemma-3-1b-it-q4_k_m", "ggml-org/gemma-3-1b-it-GGUF", "f9c28bcd85737ffc5aef028638d3341d49869c27", "gemma-3-1b-it-Q4_K_M.gguf", 806058240, "8ccc5cd1f1b3602548715ae25a66ed73fd5dc68a210412eea643eb20eb75a135", "Gemma Terms of Use"),
        new("llama-3.2-3b-instruct-q4_k_m", "bartowski/Llama-3.2-3B-Instruct-GGUF", "5ab33fa94d1d04e903623ae72c95d1696f09f9e8", "Llama-3.2-3B-Instruct-Q4_K_M.gguf", 2019377696, "6c1a2b41161032677be168d354123594c0e6e67d2b9227c84f296ad037c728ff", "Llama 3.2 Community License"),
        new("qwen3-4b-q4_k_m", "Qwen/Qwen3-4B-GGUF", "bc640142c66e1fdd12af0bd68f40445458f3869b", "Qwen3-4B-Q4_K_M.gguf", 2497280256, "7485fe6f11af29433bc51cab58009521f205840f5b4ae3a32fa7f92e8534fdf5", "Apache-2.0"),
    ];

    /// <summary>The catalogue entry with this id, or null: a name outside the catalogue is refused, never fetched.</summary>
    public static LlamaCppModel? Find(string id) => Models.FirstOrDefault(model => string.Equals(model.Id, id, StringComparison.Ordinal));
}
