using iTerminal.Application.AI;

namespace iTerminal.Core.Test.Helper;

/// <summary>An <see cref="IAiModelSelection"/> that keeps the choice in memory and records each activation.</summary>
public sealed class FakeAiModelSelection : IAiModelSelection
{
    public FakeAiModelSelection(AiModelChoice? active = null)
    {
        Active = active ?? new AiModelChoice("Ollama", AiProvider.Ollama, "http://localhost:11434/v1/", "llama3.2:latest", string.Empty);
    }

    public AiModelChoice Active { get; private set; }

    public AiOptions EffectiveOptions => Active.ApplyTo(new AiOptions());

    public List<AiModelChoice> Activations { get; } = [];

    public void Activate(AiModelChoice choice)
    {
        Activations.Add(choice);
        Active = choice;
    }
}
