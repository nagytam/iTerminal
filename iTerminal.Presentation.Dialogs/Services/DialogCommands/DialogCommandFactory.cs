using System.Linq;
using System.Reflection;
using iConsole.Commands;
using iConsole.Dialogs;
using Microsoft.Extensions.DependencyInjection;

namespace iTerminal.Presentation.Services.DialogCommands;

public sealed class DialogCommandFactory(IServiceProvider services) : IDialogCommandFactory
{
    public IDialogCommandScope CreateScope() => new Scope(services);

    private sealed class Scope(IServiceProvider root) : IDialogCommandScope, IServiceProvider
    {
        private readonly Dictionary<Type, object> _dialogs = [];

        public ICommand Command(DialogCommandKind kind, params object[] args) =>
            (ICommand)ActivatorUtilities.CreateInstance(this, DialogCommandTypes.Of(kind), args.Where(arg => arg is not null).ToArray());

        public bool Supports(DialogCommandKind kind)
        {
            Type command = DialogCommandTypes.Of(kind);
            if (command.GetProperty("IsSupported", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) is false)
            {
                return false;
            }

            Type? dialog = DialogTypeOf(command);
            return dialog is null || GetService(dialog) is not null;
        }

        /// <summary>The dialog a command shows: the argument of its ShowDialogCommand base, when it has one.</summary>
        private static Type? DialogTypeOf(Type command)
        {
            for (Type? type = command.BaseType; type is not null; type = type.BaseType)
            {
                if (type.IsGenericType && type.GetGenericTypeDefinition().Name.StartsWith("ShowDialogCommand`", StringComparison.Ordinal))
                {
                    return type.GetGenericArguments()[0];
                }
            }

            return null;
        }

        /// <summary>
        /// Whether the command can be offered here: the operating system has it, and its dialog is registered. A menu entry for a
        /// dialog that is not registered is left off.
        /// </summary>
        public object? GetService(Type serviceType)
        {
            if (!typeof(Dialog).IsAssignableFrom(serviceType))
            {
                return root.GetService(serviceType);
            }

            if (_dialogs.TryGetValue(serviceType, out object? dialog))
            {
                return dialog;
            }

            // A dialog that is not registered is null, so an optional parameter of a command takes its default.
            dialog = root.GetService(serviceType);
            if (dialog is not null)
            {
                _dialogs[serviceType] = dialog;
            }

            return dialog;
        }
    }
}
