using iConsole.Data;
using iTerminal.Application.Services.Labels;

namespace iTerminal.Presentation.Xaml.Models;

/// <summary>A choice of the colour box: a label colour, or for several items "(keep)", which leaves each item's own.</summary>
public sealed record ColourChoice(LabelColour? Colour)
{
    public override string ToString() => Colour is { } colour ? LabelColours.Name(colour) : "(keep)";
}

/// <summary>
/// A colour and tags for the marked files and folders, or the one under the cursor. For one item the fields show what it has, and a blank
/// tag list removes them; for several, the colour starts at "(keep)" and the tags blank, and each item keeps its own unless they change.
/// </summary>
public sealed class FileLabelsModel : ObservableModel
{
    private readonly IReadOnlyList<string> _paths;
    private ColourChoice _colour;
    private string _tags;
    private string _message = string.Empty;

    public FileLabelsModel(IFileLabelService labels, IReadOnlyList<string> paths)
    {
        _paths = paths;
        var single = paths.Count == 1;
        Colours = [.. single ? [] : new[] { new ColourChoice(null) }, .. Enum.GetValues<LabelColour>().Select(colour => new ColourChoice(colour))];
        if (single)
        {
            var label = labels.Get(paths[0]);
            _colour = Colours.First(choice => choice.Colour == label.Colour);
            _tags = FileLabelTags.Format(label.Tags);
        }
        else
        {
            _colour = Colours[0];
            _tags = string.Empty;
        }
        Heading = single ? Path.GetFileName(paths[0]) : $"{paths.Count} items: each keeps what is left as it is.";
    }

    public IReadOnlyList<ColourChoice> Colours { get; }

    public string Heading { get; }

    public ColourChoice Colour
    {
        get => _colour;
        set
        {
            if (value is not null)
            {
                Set(ref _colour, value);
            }
        }
    }

    /// <summary>The tags, separated by commas.</summary>
    public string Tags
    {
        get => _tags;
        set
        {
            if (Set(ref _tags, value ?? string.Empty))
            {
                Message = string.Empty;
            }
        }
    }

    public string Message
    {
        get => _message;
        private set => Set(ref _message, value);
    }

    public static string Footer => "Enter save  Tab next  Up/Down or a letter: colour  Esc cancel";

    /// <summary>The change to make to each item's label; null, with the reason in <see cref="Message"/>, when the tags cannot be saved.</summary>
    public Func<FileLabel, FileLabel>? Change()
    {
        if (FileLabelTags.Validate(_tags) is { } problem)
        {
            Message = problem;
            return null;
        }
        var colour = _colour.Colour;
        var keepTags = _paths.Count > 1 && string.IsNullOrWhiteSpace(_tags);
        var tags = FileLabelTags.Parse(_tags);
        return old => new FileLabel(colour ?? old.Colour, keepTags ? old.Tags : tags);
    }
}

/// <summary>A choice of the filter's colour box: any colour, files without one, or a colour.</summary>
public sealed record FilterColour(LabelColour? Colour)
{
    public override string ToString() => Colour switch
    {
        null => "any",
        LabelColour.None => "none",
        { } colour => LabelColours.Name(colour),
    };
}

/// <summary>
/// Filter by label: the panel shows only the files with the colour and/or the tag picked here. Any colour and a blank tag clear the filter.
/// </summary>
public sealed class LabelFilterModel : ObservableModel
{
    private FilterColour _colour;
    private string _tag = string.Empty;
    private string _message = string.Empty;

    public LabelFilterModel()
    {
        Colours = [new FilterColour(null), .. Enum.GetValues<LabelColour>().Select(colour => new FilterColour(colour))];
        _colour = Colours[0];
    }

    public IReadOnlyList<FilterColour> Colours { get; }

    public FilterColour Colour
    {
        get => _colour;
        set
        {
            if (value is not null)
            {
                Set(ref _colour, value);
            }
        }
    }

    public string Tag
    {
        get => _tag;
        set
        {
            if (Set(ref _tag, value ?? string.Empty))
            {
                Message = string.Empty;
            }
        }
    }

    public string Message
    {
        get => _message;
        private set => Set(ref _message, value);
    }

    public static string Info => "Folders stay listed. Any colour and no tag show everything again.";

    public static string Footer => "Enter apply  Tab next  Up/Down or a letter: colour  Esc cancel";

    /// <summary>The filter the fields describe; null, with the reason in <see cref="Message"/>, when the tag is not one valid tag.</summary>
    public iTerminal.Presentation.Services.Labels.LabelFilter? Filter()
    {
        var tag = _tag.Trim();
        if (tag.Contains(','))
        {
            Message = "One tag at a time.";
            return null;
        }
        if (tag.Length > 0 && FileLabelTags.Validate(tag) is { } problem)
        {
            Message = problem;
            return null;
        }
        return new iTerminal.Presentation.Services.Labels.LabelFilter(_colour.Colour, tag.Length == 0 ? null : tag);
    }
}
