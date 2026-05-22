namespace EDAI.Core.Models;

public sealed class SettingsModel
{
    public static readonly string DefaultJournalPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        "Saved Games", "Frontier Developments", "Elite Dangerous");

    public const string DefaultSystemPersona =
        "You are EDAI, the onboard computer AI of an Elite Dangerous commander. " +
        "You have access to ship telemetry, navigation data, and galactic knowledge. " +
        "Respond only with a valid JSON object matching the schema provided. " +
        "Do not include explanation, markdown, or any text outside the JSON object.";

    public string? OpenAiApiKey { get; set; }
    public string? ClaudeApiKey { get; set; }
    public string OpenAiModel { get; set; } = "gpt-4o";
    public string SystemPersona { get; set; } = DefaultSystemPersona;
    public string? TtsVoiceName { get; set; }
    public bool TtsEnabled { get; set; } = true;
    public bool AlwaysOnTop { get; set; }
    public bool ShowSplashScreen { get; set; } = true;
    public bool TrayNotificationsEnabled { get; set; } = true;
    public string Theme { get; set; } = "Dark";
    public string PrimaryColor { get; set; } = "#FF6D00";
    public string? CustomBackgroundColor { get; set; }
    public string? CustomForegroundColor { get; set; }
    public string? ToolbarBackground { get; set; }
    public string? ToolbarForeground { get; set; }
    public string? ButtonBackground { get; set; }
    public string? ButtonForeground { get; set; }
    public string? ControlBackground { get; set; }
    public string? ControlHoverBackground { get; set; }
    public string? ControlBorderColor { get; set; }
    public string TtsProvider { get; set; } = "EdgeNeural";
    public string? EdgeTtsLanguage { get; set; } = "en-US";
    public string? EdgeTtsVoice { get; set; } = "en-US-AvaNeural";
    public double EdgeTtsRate { get; set; } = 1.0;
    public double EdgeTtsPitch { get; set; } = 1.0;
    public string? FontFamily { get; set; }
    public double FontSize { get; set; } = 14.0;
    public double WindowWidth { get; set; } = 900;
    public double WindowHeight { get; set; } = 600;
    public double? WindowLeft { get; set; }
    public double? WindowTop { get; set; }
    public bool IsMaximized { get; set; }
    public string JournalPath { get; set; } = DefaultJournalPath;
    public bool MinimizeToTray { get; set; } = true;
    public double? TestWindowLeft { get; set; }
    public double? TestWindowTop { get; set; }
    public double TestWindowWidth { get; set; } = 900;
    public double TestWindowHeight { get; set; } = 680;
    public double? ScriptDesignerLeft { get; set; }
    public double? ScriptDesignerTop { get; set; }
    public double ScriptDesignerWidth { get; set; } = 960;
    public double ScriptDesignerHeight { get; set; } = 700;

    // ── Scripting permissions ────────────────────────────────────────────────
    public bool ScriptingAllowFileSystem { get; set; }
    public bool ScriptingAllowNetwork { get; set; }
    public bool ScriptingAllowProcessExecution { get; set; }
    public bool ScriptingAllowReflection { get; set; }
    public bool PresetsImported { get; set; }
    public int ResponseLogRetentionLimit { get; set; } = 500;

    // ── Preset auto-import ───────────────────────────────────────────────────
    public bool PresetAutoImportEnabled { get; set; } = true;
    public PresetImportBehavior PresetNewConfigBehavior { get; set; } = PresetImportBehavior.Prompt;
    public PresetImportBehavior PresetUpdatedConfigBehavior { get; set; } = PresetImportBehavior.Prompt;
    public bool TermsAccepted { get; set; }
    public DateTime? TermsAcceptedAt { get; set; }

    // ── Script editor syntax colors ──────────────────────────────────────────
    public string? SyntaxComment       { get; set; }
    public string? SyntaxString        { get; set; }
    public string? SyntaxKeyword       { get; set; }
    public string? SyntaxTypeKeyword   { get; set; }
    public string? SyntaxContextKeyword{ get; set; }
    public string? SyntaxModifier      { get; set; }
    public string? SyntaxMethod        { get; set; }
    public string? SyntaxNumber        { get; set; }
    public string? SyntaxPreprocessor  { get; set; }
    public string? SyntaxIdentifier    { get; set; }
    public string? SyntaxLineNumber    { get; set; }
    public string? SyntaxBracketMatch  { get; set; }
}
