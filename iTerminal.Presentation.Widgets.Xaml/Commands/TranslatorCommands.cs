using iConsole.Commands;
using iConsole.Data;
using iTerminal.Presentation.Widgets.Xaml.Dialogs;

namespace iTerminal.Presentation.Widgets.Xaml.Commands;

/// <summary>The translator's commands share a dialog and stand aside while a picker is open.</summary>
public abstract class TranslatorCommand(TranslatorDialog dialog, ConsoleKey key) : Command
{
    protected TranslatorDialog Dialog => dialog;

    public override Key? Key { get; init; } = new(key, false, false, false);

    public override bool CanExecute() => base.CanExecute() && !dialog.IsPickerOpen;
}

/// <summary>F5: translates the text.</summary>
public sealed class TranslateCommand(TranslatorDialog dialog) : TranslatorCommand(dialog, ConsoleKey.F5)
{
    public override string Title => "Translate";

    public override Task ExecuteAsync(object? args)
    {
        Dialog.ViewModel.Translate();
        return Task.CompletedTask;
    }
}

/// <summary>F6: swaps the languages, the translation becoming the text.</summary>
public sealed class SwapLanguagesCommand(TranslatorDialog dialog) : TranslatorCommand(dialog, ConsoleKey.F6)
{
    public override string Title => "Swap";

    public override Task ExecuteAsync(object? args)
    {
        Dialog.ViewModel.Swap();
        return Task.CompletedTask;
    }
}

/// <summary>F7: detects the language of the text.</summary>
public sealed class DetectLanguageCommand(TranslatorDialog dialog) : TranslatorCommand(dialog, ConsoleKey.F7)
{
    public override string Title => "Detect";

    public override Task ExecuteAsync(object? args)
    {
        Dialog.ViewModel.Detect();
        return Task.CompletedTask;
    }
}

/// <summary>F8: clears the text and the translation, asking first when there is text.</summary>
public sealed class ClearTranslationCommand(TranslatorDialog dialog) : TranslatorCommand(dialog, ConsoleKey.F8)
{
    public override string Title => "Clear";

    public override Task ExecuteAsync(object? args)
    {
        Dialog.ViewModel.Clear();
        return Task.CompletedTask;
    }
}
