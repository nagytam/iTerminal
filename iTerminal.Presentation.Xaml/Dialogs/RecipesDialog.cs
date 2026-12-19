using iConsole.Controls.Editors;
using iConsole.Data;
using iConsole.Services;
using iConsole.Xaml;
using iTerminal.Domain.Model.Recipes;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Xaml.Dialogs;

/// <summary>Tools > Recipes: the recipe list with the highlighted one's ingredients and steps. Its layout is in <c>RecipesDialog.xaml</c>.</summary>
public sealed partial class RecipesDialog : XamlDialog
{
    public override IEnumerable<(string Key, string Description)> GetKeyHints()
    {
        yield return ("Up/Down", "Move over the recipes");
        yield return ("N", "Add a recipe of your own");
        yield return ("E", "Change your recipe (not the preloaded ones)");
        yield return ("D/Delete", "Delete your recipe (asks first)");
        yield return ("Esc", "Close the recipes");
    }

    private readonly IServiceProvider _services;

    public RecipesDialog(IThemeService themeService, IServiceProvider services, RecipesModel model)
        : base("Recipes", themeService)
    {
        _services = services;
        ViewModel = model;
        InitializeComponent(services, ViewModel);
        ViewModel.Read();
    }

    public RecipesModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => RecipeList;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Parent.ViewSize.Width, Parent.ViewSize.Height);

    public override void OnIdle()
    {
        ViewModel.Tick();
        base.OnIdle();
    }

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType != KeyPressType.Down)
        {
            return await base.HandleKeyEventAsync(keyEvent);
        }
        var plain = !keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift;
        if (ViewModel.IsAsking && keyEvent.ConsoleKey != ConsoleKey.Escape)
        {
            ViewModel.Answer(plain && char.ToLowerInvariant(keyEvent.KeyChar) == 'y');
            return true;
        }
        if (plain && RecipeList.IsFocused)
        {
            switch (keyEvent.ConsoleKey)
            {
                case ConsoleKey.N or ConsoleKey.Insert:
                    await OpenFormAsync(null);
                    return true;
                case ConsoleKey.E or ConsoleKey.F2 or ConsoleKey.Enter:
                    if (ViewModel.Editable() is { } recipe)
                    {
                        await OpenFormAsync(recipe);
                    }
                    return true;
                case ConsoleKey.D or ConsoleKey.Delete:
                    ViewModel.AskDelete();
                    return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    private Task OpenFormAsync(Recipe? existing) =>
        ShowDialogAsync(new RecipeFormDialog(ThemeService, _services, new RecipeFormModel(existing),
            recipe => ViewModel.Save(recipe, existing is null)));
}

/// <summary>The recipe form. Its layout is in <c>RecipeFormDialog.xaml</c>.</summary>
public sealed partial class RecipeFormDialog : XamlDialog
{
    private readonly Action<Recipe> _saved;

    public RecipeFormDialog(IThemeService themeService, IServiceProvider services, RecipeFormModel model, Action<Recipe> saved)
        : base("Recipe", themeService)
    {
        ViewModel = model;
        _saved = saved;
        InitializeComponent(services, ViewModel);
        // An editor takes no focus unless told to; here both are fields of the form.
        IngredientsEditor.CanFocus = true;
        StepsEditor.CanFocus = true;
        Fill(IngredientsEditor, model.StartIngredients);
        Fill(StepsEditor, model.StartSteps);
    }

    public RecipeFormModel ViewModel { get; }

    protected override iConsole.Controls.IControl? InitialFocus => TitleBox;

    protected override Size? PreferredSize => Parent is null ? null : new Size(Parent.ViewSize.Width, Parent.ViewSize.Height);

    public override async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        if (keyEvent.KeyPressType == KeyPressType.Down)
        {
            if (keyEvent.ConsoleKey == ConsoleKey.S && keyEvent.Control && !keyEvent.Alt && !keyEvent.Shift)
            {
                if (ViewModel.Build(Lines(IngredientsEditor), Lines(StepsEditor)) is { } recipe)
                {
                    Close();
                    _saved(recipe);
                }
                return true;
            }
            // Tab steps through the four fields in order; the editors would otherwise take it as text.
            if (keyEvent.ConsoleKey == ConsoleKey.Tab && !keyEvent.Control && !keyEvent.Alt)
            {
                iConsole.Controls.IControl[] fields = [TitleBox, OriginBox, IngredientsEditor, StepsEditor];
                var at = Array.FindIndex(fields, field => field.IsFocused);
                var next = (at < 0 ? 0 : at + (keyEvent.Shift ? fields.Length - 1 : 1)) % fields.Length;
                fields[next].SetFocus();
                return true;
            }
            if (keyEvent.ConsoleKey == ConsoleKey.Enter && !keyEvent.Control && (TitleBox.IsFocused || OriginBox.IsFocused))
            {
                (TitleBox.IsFocused ? (iConsole.Controls.IControl)OriginBox : IngredientsEditor).SetFocus();
                return true;
            }
        }
        return await base.HandleKeyEventAsync(keyEvent);
    }

    private static void Fill(TextEditorControl editor, IReadOnlyList<string> lines)
    {
        var list = new ConcurrentList<string>();
        list.ReplaceAll(lines.Count == 0 ? [string.Empty] : lines);
        editor.TextModel.Lines = list;
        editor.TextModel.TriggerPropertyChanged();
    }

    private static IReadOnlyList<string> Lines(TextEditorControl editor) => editor.TextModel.Lines.AsArray();
}
