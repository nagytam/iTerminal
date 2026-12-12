using iTerminal.Application.Services;
using iConsole.Controls;
using iConsole.Controls.Buttons;
using iConsole.Localization;
using iConsole.Services;
using iTerminal.Application.DevelopmentStudio.Copilot.Permissions;
using iTerminal.Application.DevelopmentStudio.Copilot.Runtime;
using iTerminal.Application.DevelopmentStudio.Copilot.Settings;
using iTerminal.Application.DevelopmentStudio.Workloads.Services;

namespace iTerminal.Application.DevelopmentStudio.Dialogs;

/// <summary>
/// The Copilot settings: the approval mode, the model provider (the GitHub Copilot account, or an OpenAI-compatible endpoint such as Ollama
/// with its URL and key variable), the model and its reasoning effort, the Copilot CLI, and the folders of skills and custom agents. The
/// choices apply to the sessions started after them. Every change is saved as it is made (the text boxes raise
/// <see cref="TextBox.ValueChanged"/>); the check button asks the CLI, and the endpoint, whether the model is reachable.
/// </summary>
public class StudioCopilotSettingsTabPage : StudioSettingsTabPage
{
    private static readonly CopilotApprovalMode[] ApprovalModes = Enum.GetValues<CopilotApprovalMode>();
    private static readonly CopilotProvider[] Providers = Enum.GetValues<CopilotProvider>();

    private readonly ICopilotRuntime _runtime;
    private readonly ComboBox<CopilotApprovalMode> _approval;
    private readonly TextBox _model;
    private readonly ComboBox<string> _effort;
    private readonly ComboBox<CopilotProvider> _provider;
    private readonly TextBox _baseUrl;
    private readonly TextBox _apiKeyEnvVar;
    private readonly Label _baseUrlLabel;
    private readonly Label _apiKeyEnvVarLabel;
    private readonly TextBox _cliPath;
    private readonly TextBox _skillFolders;
    private readonly TextBox _agentFolders;
    private readonly Label _modelLabel;
    private readonly Label _cliPathLabel;
    private readonly Label _skillFoldersLabel;
    private readonly Label _agentFoldersLabel;
    private readonly Label _hintLabel;
    private readonly Label _statusLabel;
    private readonly Button _check;
    private readonly Lock _gate = new();
    private string? _pendingStatus;

    public StudioCopilotSettingsTabPage(ISettingsService settings, ICopilotRuntime runtime, IBeepService beepService, IDateTimeProviderService dateTimeProviderService, IThemeService themeService)
        : base(UiText.Get("DevelopmentStudioSettings.TabCopilot", "6-Copilot"), settings, themeService)
    {
        HotConsoleKey = ConsoleKey.D6;
        _runtime = runtime;

        _approval = new ComboBox<CopilotApprovalMode>(themeService)
        {
            Label = UiText.Get("DevelopmentStudioSettings.CopilotApproval", "Approve the agent's actions"),
            DisplaySelector = ApprovalHeading,
        };
        _approval.SetItems(ApprovalModes);
        _approval.ValueChanged += OnChanged;

        _modelLabel = new Label(UiText.Get("DevelopmentStudioSettings.CopilotModel", "Model (empty: the runtime's default)"), themeService);
        _model = new TextBox(beepService, dateTimeProviderService, themeService) { CanFocus = true };
        _model.ValueChanged += OnChanged;

        _effort = new ComboBox<string>(themeService)
        {
            Label = UiText.Get("DevelopmentStudioSettings.CopilotEffort", "Reasoning effort"),
            DisplaySelector = effort => effort.Length == 0 ? UiText.Get("DevelopmentStudioSettings.CopilotEffortDefault", "model's default") : effort,
        };
        _effort.SetItems(CopilotSettings.ReasoningEfforts);
        _effort.ValueChanged += OnChanged;

        _provider = new ComboBox<CopilotProvider>(themeService)
        {
            Label = UiText.Get("DevelopmentStudioSettings.CopilotProvider", "Model provider"),
            DisplaySelector = ProviderHeading,
        };
        _provider.SetItems(Providers);
        _provider.ValueChanged += OnChanged;

        _baseUrlLabel = new Label(UiText.Get("DevelopmentStudioSettings.CopilotBaseUrl", "Endpoint URL (empty: the AI chat's endpoint)"), themeService);
        _baseUrl = new TextBox(beepService, dateTimeProviderService, themeService) { CanFocus = true };
        _baseUrl.ValueChanged += OnChanged;

        _apiKeyEnvVarLabel = new Label(UiText.Get("DevelopmentStudioSettings.CopilotApiKeyEnvVar", "API key environment variable (empty: the AI chat's)"), themeService);
        _apiKeyEnvVar = new TextBox(beepService, dateTimeProviderService, themeService) { CanFocus = true };
        _apiKeyEnvVar.ValueChanged += OnChanged;

        _cliPathLabel = new Label(UiText.Get("DevelopmentStudioSettings.CopilotCliPath", "Copilot CLI path (empty: copilot on the PATH)"), themeService);
        _cliPath = new TextBox(beepService, dateTimeProviderService, themeService) { CanFocus = true };
        _cliPath.ValueChanged += OnChanged;

        _skillFoldersLabel = new Label(UiText.Get("DevelopmentStudioSettings.CopilotSkillFolders", "Skill folders, separated by ;"), themeService);
        _skillFolders = new TextBox(beepService, dateTimeProviderService, themeService) { CanFocus = true };
        _skillFolders.ValueChanged += OnChanged;

        _agentFoldersLabel = new Label(UiText.Get("DevelopmentStudioSettings.CopilotAgentFolders", "Custom agent folders, separated by ;"), themeService);
        _agentFolders = new TextBox(beepService, dateTimeProviderService, themeService) { CanFocus = true };
        _agentFolders.ValueChanged += OnChanged;

        _check = new Button(UiText.Get("DevelopmentStudioSettings.CopilotCheck", "Check the sign-in and the models"), new StudioActionCommand(UiText.Get("DevelopmentStudioSettings.CopilotCheck", "Check the sign-in and the models"), CheckSignIn), themeService)
        {
            CanFocus = true,
        };
        _statusLabel = new Label(string.Empty, themeService);
        _hintLabel = new Label(UiText.Get("DevelopmentStudioSettings.CopilotHint", "A new chat session creates its own worktree. Closing the dialog keeps the sessions running; the settings apply to the sessions started after them."), themeService);

        AddControl(_approval);
        AddControl(_provider);
        AddControl(_baseUrlLabel);
        AddControl(_baseUrl);
        AddControl(_apiKeyEnvVarLabel);
        AddControl(_apiKeyEnvVar);
        AddControl(_modelLabel);
        AddControl(_model);
        AddControl(_effort);
        AddControl(_cliPathLabel);
        AddControl(_cliPath);
        AddControl(_skillFoldersLabel);
        AddControl(_skillFolders);
        AddControl(_agentFoldersLabel);
        AddControl(_agentFolders);
        AddControl(_check);
        AddControl(_statusLabel);
        AddControl(_hintLabel);
    }

    private static string ApprovalHeading(CopilotApprovalMode mode) => mode switch
    {
        CopilotApprovalMode.ReadOnly => UiText.Get("DevelopmentStudioSettings.CopilotApprovalReadOnly", "Refuse every action but reads"),
        _ => UiText.Get("DevelopmentStudioSettings.CopilotApprovalAsk", "Ask for each change, command or network request"),
    };

    private static string ProviderHeading(CopilotProvider provider) => provider switch
    {
        CopilotProvider.FollowAiChat => UiText.Get("DevelopmentStudioSettings.CopilotProviderAiChat", "Follow the AI chat (Ollama; otherwise the GitHub account)"),
        CopilotProvider.OpenAiCompatible => UiText.Get("DevelopmentStudioSettings.CopilotProviderOpenAi", "OpenAI-compatible endpoint (such as Ollama)"),
        _ => UiText.Get("DevelopmentStudioSettings.CopilotProviderGitHub", "GitHub Copilot account"),
    };

    protected override void OnLoad()
    {
        CopilotOptions options = CopilotSettings.Read(Settings);
        _approval.SelectedIndex = Array.IndexOf(ApprovalModes, options.ApprovalMode);
        _provider.SelectedIndex = Array.IndexOf(Providers, options.Provider);
        _baseUrl.Text = options.BaseUrl;
        _apiKeyEnvVar.Text = options.ApiKeyEnvVar;
        _effort.SelectedIndex = Math.Max(0, CopilotSettings.ReasoningEfforts.ToList().IndexOf(options.ReasoningEffort));
        _model.Text = options.Model;
        _cliPath.Text = options.CliPath;
        _skillFolders.Text = string.Join(';', options.SkillFolders);
        _agentFolders.Text = string.Join(';', options.AgentFolders);
    }

    /// <summary>Saves every choice of the page.</summary>
    protected override void Save()
    {
        Settings.Set(CopilotSettings.ApprovalModeKey, ApprovalModes[Math.Max(0, _approval.SelectedIndex)].ToString());
        Settings.Set(CopilotSettings.ReasoningEffortKey, CopilotSettings.ReasoningEfforts[Math.Max(0, _effort.SelectedIndex)]);
        Settings.Set(CopilotSettings.ProviderKey, Providers[Math.Max(0, _provider.SelectedIndex)].ToString());
        SaveTextFields();
    }

    /// <summary>Applies the result of the sign-in check, which runs off the UI thread.</summary>
    public override void OnIdle()
    {
        base.OnIdle();
        string? status;
        lock (_gate)
        {
            status = _pendingStatus;
            _pendingStatus = null;
        }

        if (status is not null) _statusLabel.Text = status;
    }

    public override void OnInitializeLayout()
    {
        base.OnInitializeLayout();
        int row = 1;
        Place(_approval, 0, row, ViewSize.Width);
        row += 2;
        Place(_provider, 0, row, ViewSize.Width);
        row += 2;
        Place(_baseUrlLabel, 0, row, ViewSize.Width);
        Place(_baseUrl, 0, row + 1, ViewSize.Width);
        row += 3;
        Place(_apiKeyEnvVarLabel, 0, row, ViewSize.Width);
        Place(_apiKeyEnvVar, 0, row + 1, ViewSize.Width);
        row += 3;
        Place(_modelLabel, 0, row, ViewSize.Width);
        Place(_model, 0, row + 1, ViewSize.Width);
        row += 3;
        Place(_effort, 0, row, ViewSize.Width);
        row += 2;
        Place(_cliPathLabel, 0, row, ViewSize.Width);
        Place(_cliPath, 0, row + 1, ViewSize.Width);
        row += 3;
        Place(_skillFoldersLabel, 0, row, ViewSize.Width);
        Place(_skillFolders, 0, row + 1, ViewSize.Width);
        row += 3;
        Place(_agentFoldersLabel, 0, row, ViewSize.Width);
        Place(_agentFolders, 0, row + 1, ViewSize.Width);
        row += 3;
        Place(_check, 0, row, ViewSize.Width);
        Place(_statusLabel, 0, row + 1, ViewSize.Width);
        Place(_hintLabel, 0, row + 3, ViewSize.Width);
    }

    private void SaveTextFields()
    {
        SaveIfChanged(CopilotSettings.BaseUrlKey, _baseUrl.Text.Trim());
        SaveIfChanged(CopilotSettings.ApiKeyEnvVarKey, _apiKeyEnvVar.Text.Trim());
        SaveIfChanged(CopilotSettings.ModelKey, _model.Text.Trim());
        SaveIfChanged(CopilotSettings.CliPathKey, _cliPath.Text.Trim());
        SaveIfChanged(CopilotSettings.SkillFoldersKey, StudioSettings.EncodeList(Folders(_skillFolders.Text)));
        SaveIfChanged(CopilotSettings.AgentFoldersKey, StudioSettings.EncodeList(Folders(_agentFolders.Text)));
    }

    private void SaveIfChanged(string key, string value)
    {
        if ((Settings.Get(key) ?? string.Empty) != value) Settings.Set(key, value);
    }

    /// <summary>The folders a text field names, separated by semicolons; blank entries are dropped.</summary>
    private static List<string> Folders(string text) =>
        text.Split(';').Select(folder => folder.Trim()).Where(folder => folder.Length > 0).ToList();

    /// <summary>Asks the runtime for the sign-in and the models, off the UI thread; the result is shown by <see cref="OnIdle"/>.</summary>
    private void CheckSignIn()
    {
        CopilotOptions options = CopilotSettings.Read(Settings);
        SetPendingStatus(UiText.Get("DevelopmentStudioSettings.CopilotChecking", "Checking the Copilot CLI..."));
        _ = CheckAsync(options);
    }

    private async Task CheckAsync(CopilotOptions options)
    {
        CopilotRuntimeStatus status = await _runtime.GetStatusAsync(options);
        string models = status.Models.Count == 0 ? "-" : string.Join(", ", status.Models);
        string text = (status.IsEndpoint, status.IsAuthenticated) switch
        {
            (true, true) => string.Format(UiText.Get("DevelopmentStudioSettings.CopilotEndpointReachable", "Endpoint {0} answers. Models: {1}."), status.Login, models),
            (true, false) => string.Format(UiText.Get("DevelopmentStudioSettings.CopilotEndpointUnreachable", "Endpoint not reached: {0}"), status.Message),
            (false, true) => string.Format(UiText.Get("DevelopmentStudioSettings.CopilotSignedIn", "Signed in as {0}. Models: {1}."), status.Login, models),
            _ => string.Format(UiText.Get("DevelopmentStudioSettings.CopilotNotSignedIn", "Not signed in: {0} Run copilot and sign in, then check again."), status.Message),
        };
        SetPendingStatus(text);
    }

    private void SetPendingStatus(string text)
    {
        lock (_gate) _pendingStatus = text;
    }
}
