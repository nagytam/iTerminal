using iConsole.Commands;

namespace iTerminal.Presentation.Services.DialogCommands;

/// <summary>
/// For the null-object fallbacks that build a menu or bar without a container: every command it hands out does nothing and is
/// never enabled.
/// </summary>
public sealed class InertDialogCommandFactory : IDialogCommandFactory
{
    public static InertDialogCommandFactory Instance { get; } = new();

    public IDialogCommandScope CreateScope() => Scope.Instance;

    private sealed class Scope : IDialogCommandScope
    {
        public static Scope Instance { get; } = new();

        public ICommand Command(DialogCommandKind kind, params object[] args) => new InertCommand();

        public bool Supports(DialogCommandKind kind) => false;
    }

    private sealed class InertCommand : Command
    {
        public override string Title => string.Empty;

        public override bool CanExecute() => false;

        public override Task ExecuteAsync(object? args) => Task.CompletedTask;
    }
}
