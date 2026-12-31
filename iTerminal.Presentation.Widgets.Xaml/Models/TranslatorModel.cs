using iConsole.Localization;
using iTerminal.Application.Services;
using iTerminal.Presentation.Widgets.Services.Translation;
using iTerminal.Presentation.Widgets.Xaml.Services;
using iTerminal.Presentation.Xaml.Models;

namespace iTerminal.Presentation.Widgets.Xaml.Models;

/// <summary>A language in the From or To list; the From list starts with "Detect language".</summary>
public sealed record LanguageChoice(TranslationLanguage Language)
{
    public override string ToString() => Language.Code == TranslationLanguages.Auto
        ? UiText.Get("Translator.DetectLanguage", "Detect language")
        : Language.Name;
}

/// <summary>An engine in the Engine list.</summary>
public sealed record EngineChoice(TranslationEngine Engine)
{
    public override string ToString() => TranslatorModel.EngineLabel(Engine);
}

/// <summary>
/// The translator: a text, the languages to translate it from and to, the engine, and the translation. F5 translates, F6 swaps the languages
/// and makes the translation the new text, F7 detects the text's language, and F8 clears both (twice, when there is text: it asks first). The
/// languages and the engine are remembered under their settings keys. Requests run through one <see cref="LatestRequest{TOutcome}"/>.
/// </summary>
public sealed class TranslatorModel : ObservableModel
{
    private static readonly TranslationLanguage DetectLanguage = new(TranslationLanguages.Auto, "Detect language");

    private sealed record Outcome(string Status, string? Translation = null, string? DetectedSource = null);

    private readonly ITranslationService _service;
    private readonly ISettingsService _settings;
    private readonly LatestRequest<Outcome> _request = new();

    private string _text = string.Empty;
    private string _translation = string.Empty;
    private LanguageChoice? _from;
    private LanguageChoice? _to;
    private EngineChoice? _engine;
    private string _status = string.Empty;
    private string? _detected;
    private int _width = 40;
    private bool _clearArmed;

    public TranslatorModel(ITranslationService service, ISettingsService settings, TranslationOptions options)
    {
        _service = service;
        _settings = settings;
        FromLanguages = [new LanguageChoice(DetectLanguage), .. TranslationLanguages.All.Select(language => new LanguageChoice(language))];
        ToLanguages = [.. TranslationLanguages.All.Select(language => new LanguageChoice(language))];
        Engines = [new EngineChoice(TranslationEngine.Auto), new EngineChoice(TranslationEngine.Api), new EngineChoice(TranslationEngine.Llm)];
        _from = Find(FromLanguages, settings.Get(TranslatorFormatting.SourceKey)) ?? FromLanguages[0];
        _to = Find(ToLanguages, settings.Get(TranslatorFormatting.TargetKey))
            ?? Find(ToLanguages, TranslationLanguages.Find(options.DefaultTargetLanguage)?.Code ?? "en")
            ?? ToLanguages[0];
        _engine = Engines.FirstOrDefault(choice => choice.Engine.ToString() == settings.Get(TranslatorFormatting.EngineKey)) ?? Engines[0];
        _status = service.UnavailableReason(SelectedEngine) ?? string.Empty;
    }

    public IReadOnlyList<LanguageChoice> FromLanguages { get; }

    public IReadOnlyList<LanguageChoice> ToLanguages { get; }

    public IReadOnlyList<EngineChoice> Engines { get; }

    /// <summary>The text to translate.</summary>
    public string Text
    {
        get => _text;
        set
        {
            if (Set(ref _text, value ?? string.Empty))
            {
                OnPropertyChanged(nameof(Info));
            }
        }
    }

    public LanguageChoice? From
    {
        get => _from;
        set
        {
            if (Set(ref _from, value))
            {
                _detected = null;
                OnPropertyChanged(nameof(Info));
            }
        }
    }

    public LanguageChoice? To
    {
        get => _to;
        set => Set(ref _to, value);
    }

    public EngineChoice? Engine
    {
        get => _engine;
        set
        {
            if (Set(ref _engine, value))
            {
                OnPropertyChanged(nameof(Info));
            }
        }
    }

    /// <summary>The translation, wrapped to its pane: the viewer only scrolls sideways otherwise.</summary>
    public string Translation => string.Join('\n', TranslatorFormatting.Wrap(_translation, _width));

    /// <summary>The width the translation is wrapped to; set by the dialog from the pane.</summary>
    public int TranslationWidth
    {
        get => _width;
        set
        {
            if (value > 0 && _width != value)
            {
                _width = value;
                OnPropertyChanged(nameof(Translation));
            }
        }
    }

    /// <summary>The line under the pickers: the language the text looks to be in, or why the chosen engine cannot be used.</summary>
    public string Info
    {
        get
        {
            if (_service.UnavailableReason(SelectedEngine) is { } reason)
            {
                return $" {EngineName(SelectedEngine)} is not available: {reason}";
            }
            if (_from?.Language.Code != TranslationLanguages.Auto)
            {
                return string.Empty;
            }
            // Only the start of the text is looked at: this is read on every change.
            var code = _detected ?? _service.DetectOffline(string.Join('\n', _text.Split('\n').Take(40)))?.Code;
            if (code is null)
            {
                return UiText.Get("Translator.DetectNote", " The source language is detected when you translate.");
            }
            var format = _detected is null
                ? UiText.Get("Translator.LooksLikeGuess", " Looks like {0} (a guess).")
                : UiText.Get("Translator.LooksLike", " Looks like {0}.");
            return string.Format(format, TranslationLanguages.NameOf(code));
        }
    }

    /// <summary>The heading is indented a column.</summary>
    public static string TextHeading => " " + UiText.Get("Translator.InputHeader", "Text");

    public static string TranslationHeading => " " + UiText.Get("Translator.OutputHeader", "Translation");

    public string Status
    {
        get => _status;
        private set
        {
            if (Set(ref _status, value))
            {
                OnPropertyChanged(nameof(StatusAndHints));
            }
        }
    }

    public static string Hints => TranslatorFormatting.KeyHints;

    /// <summary>The footer row: the status first, then the key hints after "  │ ", both on one row.</summary>
    public string StatusAndHints => string.IsNullOrEmpty(_status) ? Hints : _status + "  │ " + Hints;

    public Task RequestTask => _request.Task;

    private TranslationEngine SelectedEngine => _engine?.Engine ?? TranslationEngine.Auto;

    /// <summary>F5: translates the text with the chosen languages and engine.</summary>
    public void Translate()
    {
        var text = _text;
        if (string.IsNullOrWhiteSpace(text))
        {
            Status = Say("Translator.Status.NeedText", "Type or paste a text to translate.");
            return;
        }
        var source = _from?.Language.Code ?? TranslationLanguages.Auto;
        var target = _to?.Language.Code ?? "en";
        var engine = SelectedEngine;
        Status = Say("Translator.Translating", "Translating with {0}…", EngineName(engine));
        _request.Start(
            async token =>
            {
                var result = await _service.TranslateAsync(text, source, target, engine, token);
                string from;
                if (source != TranslationLanguages.Auto)
                {
                    from = TranslationLanguages.NameOf(source);
                }
                else if (result.DetectedSource is { } detected)
                {
                    from = Say("Translator.DetectedName", "{0} (detected)", TranslationLanguages.NameOf(detected));
                }
                else
                {
                    from = Say("Translator.UnknownLanguage", "unknown language");
                }
                return new Outcome($"{from} → {TranslationLanguages.NameOf(target)} · {result.EngineName}", result.Text, result.DetectedSource);
            },
            exception => new Outcome(exception is TranslationException ? exception.Message : Say("Translator.Failed", "Translation failed: {0}", exception.Message)),
            () => new Outcome(Say("Translator.Cancelled", "Cancelled.")));
    }

    /// <summary>F7: finds the language of the text, offline when that is sure, otherwise by asking the engine.</summary>
    public void Detect()
    {
        var text = _text;
        if (string.IsNullOrWhiteSpace(text))
        {
            Status = Say("Translator.Status.NeedTextDetect", "Type or paste a text to detect its language.");
            return;
        }
        var engine = SelectedEngine;
        Status = Say("Translator.Detecting", "Detecting the language…");
        _request.Start(
            async token => await _service.DetectAsync(text, engine, token) is { } detection
                ? new Outcome(Say("Translator.Detected", "Detected {0} ({1:P0} sure)", TranslationLanguages.NameOf(detection.Code), detection.Confidence), DetectedSource: detection.Code)
                : new Outcome(Say("Translator.NoDetection", "Could not tell the language — choose it from the From list.")),
            exception => new Outcome(Say("Translator.DetectFailed", "Detection failed: {0}", exception.Message)),
            () => new Outcome(Say("Translator.Cancelled", "Cancelled.")));
    }

    /// <summary>F6: swaps the languages and makes the translation the new text, so a translation can be checked by translating it back.</summary>
    public void Swap()
    {
        // "Detect language" has no target to swap in: the language found for the text, or the offline guess, stands in.
        var source = _from?.Language.Code is { } chosen && chosen != TranslationLanguages.Auto
            ? chosen
            : _detected ?? _service.DetectOffline(_text)?.Code;
        if (source is null || TranslationLanguages.Find(source) is null)
        {
            Status = Say("Translator.Status.ChooseFromFirst", "Choose the From language first — it is needed to swap.");
            return;
        }
        var target = _to?.Language.Code;
        From = Find(FromLanguages, target) ?? FromLanguages[0];
        To = Find(ToLanguages, source) ?? Find(ToLanguages, "en");
        if (_translation.Length > 0)
        {
            Text = _translation;
        }
        SetTranslation(string.Empty);
        _detected = null;
        OnPropertyChanged(nameof(Info));
        Status = string.Empty;
    }

    /// <summary>F8: clears both texts; over a text the first press only asks.</summary>
    public void Clear()
    {
        if (_text.Length > 0 && !_clearArmed)
        {
            // A typed or pasted text is gone for good: the key asks once.
            _clearArmed = true;
            Status = Say("Translator.Status.ClearAgain", "Press F8 again to clear the text, any other key to keep it.");
            return;
        }
        _clearArmed = false;
        _request.Cancel();
        Text = string.Empty;
        SetTranslation(string.Empty);
        _detected = null;
        OnPropertyChanged(nameof(Info));
        Status = string.Empty;
    }

    /// <summary>Any key but F8 withdraws a pending clear.</summary>
    public void Disarm() => _clearArmed = false;

    /// <summary>True while a request runs: the dialog's spinner turns.</summary>
    public bool IsBusy => _request.IsBusy;

    public void OnIdle()
    {
        if (!_request.TryTake(out var outcome))
        {
            return;
        }
        if (outcome.Translation is not null)
        {
            SetTranslation(outcome.Translation);
        }
        if (outcome.DetectedSource is not null)
        {
            _detected = outcome.DetectedSource;
            OnPropertyChanged(nameof(Info));
        }
        Status = outcome.Status;
    }

    /// <summary>On close: remembers the languages and the engine, and cancels the request running.</summary>
    public void Close()
    {
        _settings.Set(TranslatorFormatting.SourceKey, _from?.Language.Code ?? TranslationLanguages.Auto);
        _settings.Set(TranslatorFormatting.TargetKey, _to?.Language.Code ?? "en");
        _settings.Set(TranslatorFormatting.EngineKey, SelectedEngine.ToString());
        _request.Cancel();
    }

    /// <summary>The engine as the lists show it, in the chosen language.</summary>
    public static string EngineLabel(TranslationEngine engine) => engine switch
    {
        TranslationEngine.Auto => UiText.Get("Translator.EngineAuto", "Automatic"),
        TranslationEngine.Api => UiText.Get("Translator.EngineApi", "Translation API"),
        TranslationEngine.Llm => UiText.Get("Translator.EngineAi", "AI model"),
        _ => engine.ToString(),
    };

    /// <summary>The engine inside a sentence: lower case in English.</summary>
    private static string EngineName(TranslationEngine engine) =>
        string.Equals(UiText.Get("Translator.EngineAuto", "Automatic"), "Automatic", StringComparison.Ordinal)
            ? EngineLabel(engine).ToLowerInvariant()
            : EngineLabel(engine);

    private static string Say(string key, string english, params object[] args) => string.Format(UiText.Get(key, english), args);

    private static LanguageChoice? Find(IReadOnlyList<LanguageChoice> choices, string? code) =>
        code is null ? null : choices.FirstOrDefault(choice => choice.Language.Code == code);

    private void SetTranslation(string translation)
    {
        _translation = translation;
        OnPropertyChanged(nameof(Translation));
    }
}
