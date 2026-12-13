using iTerminal.Application.Services.Recipes;
using iTerminal.Domain.Model.Recipes;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>One recipe in the list: its title and origin, and a mark on the ones that ship with the application.</summary>
public sealed record RecipeRow(Recipe Recipe)
{
    public override string ToString() =>
        Recipe.Title + (Recipe.Origin.Length > 0 ? $"  ({Recipe.Origin})" : string.Empty) + (Recipe.IsPreloaded ? string.Empty : "  *");
}

/// <summary>
/// Tools > Recipes: the favourite recipes of five countries and the person's own (marked *). The highlighted recipe's ingredients and steps
/// are shown under the list. N adds a recipe and E changes one in the recipe form; D removes one after a y. The preloaded recipes cannot be
/// changed or removed, and E or D on one says so. The recipes are read and written on a task and land in <see cref="Tick"/>.
/// </summary>
public sealed class RecipesModel(IRecipeService recipes) : ObservableModel
{
    public const string Footer = "N new  E edit  D delete  Esc close   * your own recipes";

    private IReadOnlyList<RecipeRow> _rows = [];
    private RecipeRow? _current;
    private IReadOnlyList<string> _details = [];
    private string _status = string.Empty;
    private Task<IReadOnlyList<Recipe>>? _read;
    private Task<string>? _write;
    private Recipe? _pendingDelete;
    private Guid? _select;

    public IReadOnlyList<RecipeRow> Rows
    {
        get => _rows;
        private set
        {
            _rows = value;
            OnPropertyChanged(nameof(Rows));
        }
    }

    public RecipeRow? Current
    {
        get => _current;
        set
        {
            if (Set(ref _current, value))
            {
                ShowDetails();
            }
        }
    }

    /// <summary>The highlighted recipe's ingredients, then its steps, numbered.</summary>
    public IReadOnlyList<string> Details
    {
        get => _details;
        private set
        {
            _details = value;
            OnPropertyChanged(nameof(Details));
        }
    }

    public string Status
    {
        get => _status;
        private set => Set(ref _status, value);
    }

    public bool IsAsking => _pendingDelete is not null;

    public void Read()
    {
        _read = recipes.GetAllAsync();
    }

    public void Tick()
    {
        if (_write is { IsCompleted: true } write)
        {
            _write = null;
            Status = write.IsFaulted ? $"The recipe could not be saved: {write.Exception?.GetBaseException().Message}" : write.Result;
            Read();
        }
        if (_read is { IsCompleted: true } read)
        {
            _read = null;
            if (read.IsFaulted)
            {
                Status = $"The recipes cannot be read: {read.Exception?.GetBaseException().Message}";
                return;
            }
            var keep = _select ?? _current?.Recipe.Id;
            _select = null;
            Rows = [.. read.Result.Select(recipe => new RecipeRow(recipe))];
            _current = Rows.FirstOrDefault(row => row.Recipe.Id == keep) ?? Rows.FirstOrDefault();
            OnPropertyChanged(nameof(Current));
            ShowDetails();
            if (Status.Length == 0)
            {
                Status = $"{Rows.Count} recipes, {Rows.Count(row => !row.Recipe.IsPreloaded)} of them your own.";
            }
        }
    }

    /// <summary>The recipe E changes, or null with the reason when there is none or it ships with the application.</summary>
    public Recipe? Editable()
    {
        if (_current?.Recipe is not { } recipe)
        {
            return null;
        }
        if (recipe.IsPreloaded)
        {
            Status = $"{recipe.Title} comes with iTerminal and cannot be changed; N adds your own.";
            return null;
        }
        return recipe;
    }

    /// <summary>The form saved a recipe: written on a task.</summary>
    public void Save(Recipe recipe, bool isNew)
    {
        _select = recipe.Id;
        Status = string.Empty;
        _write = Task.Run(async () =>
        {
            await recipes.SaveAsync(recipe);
            return isNew ? $"Added {recipe.Title}." : $"Saved {recipe.Title}.";
        });
    }

    public void AskDelete()
    {
        if (_current?.Recipe is not { } recipe)
        {
            return;
        }
        if (recipe.IsPreloaded)
        {
            Status = $"{recipe.Title} comes with iTerminal and cannot be removed.";
            return;
        }
        _pendingDelete = recipe;
        Status = $"Delete the recipe {recipe.Title}? (y/n)";
    }

    public void Answer(bool yes)
    {
        if (_pendingDelete is not { } recipe)
        {
            return;
        }
        _pendingDelete = null;
        if (!yes)
        {
            Status = "Kept.";
            return;
        }
        _write = Task.Run(async () => await recipes.DeleteAsync(recipe.Id) ? $"Deleted {recipe.Title}." : $"{recipe.Title} was already gone.");
    }

    private void ShowDetails()
    {
        if (_current?.Recipe is not { } recipe)
        {
            Details = [];
            return;
        }
        Details = [
            "Ingredients:",
            .. recipe.Ingredients.Select(item => "  - " + item),
            "Steps:",
            .. recipe.Steps.Select((step, index) => $"  {index + 1}. {step}"),
        ];
    }
}

/// <summary>
/// The recipe form: a title, an origin, and the ingredients and the steps, one a line, in two editors. Tab moves between the fields
/// (Enter in an editor starts a new line), Ctrl+S saves after the checks of <see cref="Recipe.Check"/>, Esc closes without saving.
/// </summary>
public sealed class RecipeFormModel(Recipe? existing) : ObservableModel
{
    public const string Footer = "Tab next field  Enter new line  Ctrl+S save  Esc cancel";

    private string _title = existing?.Title ?? string.Empty;
    private string _origin = existing?.Origin ?? string.Empty;
    private string _error = string.Empty;

    public bool IsNew => existing is null;

    public IReadOnlyList<string> StartIngredients => existing?.Ingredients ?? [];

    public IReadOnlyList<string> StartSteps => existing?.Steps ?? [];

    public string Heading => existing is null ? "A new recipe" : $"Change {existing.Title}";

    public string RecipeTitle { get => _title; set => Set(ref _title, value); }

    public string Origin { get => _origin; set => Set(ref _origin, value); }

    public string Error
    {
        get => _error;
        private set => Set(ref _error, value);
    }

    /// <summary>The recipe as typed, or null with the problem in <see cref="Error"/>.</summary>
    public Recipe? Build(IReadOnlyList<string> ingredients, IReadOnlyList<string> steps)
    {
        var recipe = new Recipe(existing?.Id ?? Guid.NewGuid(), RecipeTitle, Origin, ingredients, steps, IsPreloaded: false).Trimmed();
        if (recipe.Check() is { } problem)
        {
            Error = problem switch
            {
                RecipeProblem.TitleRequired => "A recipe needs a title.",
                RecipeProblem.IngredientRequired => "A recipe needs at least one ingredient.",
                RecipeProblem.StepRequired => "A recipe needs at least one step.",
                RecipeProblem.LineBreak => "Each title, origin, ingredient and step must fit on one line.",
                RecipeProblem.TooLong => "Text is too long: a title is at most 256 characters, an origin 128, and an ingredient or step 1000.",
                _ => "A recipe has at most 100 ingredients and 100 steps.",
            };
            return null;
        }
        return recipe;
    }
}
