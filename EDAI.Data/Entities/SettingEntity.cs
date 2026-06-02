namespace EDAI.Data.Entities;

public sealed class SettingEntity
{
    public int Id { get; set; }
    public string? OpenAiApiKeyEncrypted { get; set; }
    public string? ClaudeApiKeyEncrypted { get; set; }
    public string? GeminiApiKeyEncrypted { get; set; }
    public string OpenAiModel { get; set; } = "gpt-4o";
    public string? SystemPersona { get; set; }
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
    public string? JournalPath { get; set; }
    public bool MinimizeToTray { get; set; } = true;
    public double? TestWindowLeft { get; set; }
    public double? TestWindowTop { get; set; }
    public double TestWindowWidth { get; set; } = 900;
    public double TestWindowHeight { get; set; } = 680;
    public double? ScriptDesignerLeft { get; set; }
    public double? ScriptDesignerTop { get; set; }
    public double ScriptDesignerWidth { get; set; } = 960;
    public double ScriptDesignerHeight { get; set; } = 700;
    public double? SnippetBrowserLeft { get; set; }
    public double? SnippetBrowserTop { get; set; }
    public double SnippetBrowserWidth { get; set; } = 520;
    public double SnippetBrowserHeight { get; set; } = 680;
    public double? SnippetManagerLeft { get; set; }
    public double? SnippetManagerTop { get; set; }
    public double SnippetManagerWidth { get; set; } = 900;
    public double SnippetManagerHeight { get; set; } = 700;
    public double? ThemeWindowLeft { get; set; }
    public double? ThemeWindowTop { get; set; }
    public double ThemeWindowWidth { get; set; } = 900;
    public double ThemeWindowHeight { get; set; } = 700;
    public double? SettingsWindowLeft { get; set; }
    public double? SettingsWindowTop { get; set; }
    public double SettingsWindowWidth { get; set; } = 960;
    public double SettingsWindowHeight { get; set; } = 840;
    public double? HistoryWindowLeft { get; set; }
    public double? HistoryWindowTop { get; set; }
    public double HistoryWindowWidth { get; set; } = 700;
    public double HistoryWindowHeight { get; set; } = 640;
    public double? EventConfigSelectionWindowLeft { get; set; }
    public double? EventConfigSelectionWindowTop { get; set; }
    public double EventConfigSelectionWindowWidth { get; set; } = 860;
    public double EventConfigSelectionWindowHeight { get; set; } = 700;
    public bool ScriptingAllowFileSystem { get; set; }
    public bool ScriptingAllowNetwork { get; set; }
    public bool ScriptingAllowProcessExecution { get; set; }
    public bool ScriptingAllowReflection { get; set; }
    public bool ScriptingAllowGameInput { get; set; }
    public string GameInputWaitMultiplier { get; set; } = "Normal";
    public bool PresetsImported { get; set; }
    public bool PresetAutoImportEnabled { get; set; } = true;
    public int ResponseLogRetentionLimit { get; set; } = 500;
    public string PresetNewConfigBehavior { get; set; } = "Prompt";
    public string PresetUpdatedConfigBehavior { get; set; } = "Prompt";
    public bool TermsAccepted { get; set; }
    public DateTime? TermsAcceptedAt { get; set; }
    public string? SyntaxComment        { get; set; }
    public string? SyntaxString         { get; set; }
    public string? SyntaxKeyword        { get; set; }
    public string? SyntaxTypeKeyword    { get; set; }
    public string? SyntaxContextKeyword { get; set; }
    public string? SyntaxModifier       { get; set; }
    public string? SyntaxMethod         { get; set; }
    public string? SyntaxNumber         { get; set; }
    public string? SyntaxPreprocessor   { get; set; }
    public string? SyntaxIdentifier     { get; set; }
    public string? SyntaxLineNumber     { get; set; }
    public string? SyntaxBracketMatch   { get; set; }

    // ── Notification overlay ─────────────────────────────────────────────────
    public bool NotificationOverlayEnabled { get; set; }
    public double NotificationOpacity { get; set; } = 0.85;
    public int NotificationDisplayDuration { get; set; } = 8;
    public int NotificationFadeDuration { get; set; } = 600;
    public int NotificationMaxStack { get; set; } = 5;
    public double NotificationWidth { get; set; } = 380;
    public double? NotificationOverlayLeft { get; set; }
    public double? NotificationOverlayTop { get; set; }
    public int NotificationScreen { get; set; }
    public string? NotificationBackground { get; set; }
    public string? NotificationTitleColor { get; set; }
    public string? NotificationBodyColor { get; set; }
    public string? NotificationBorderColor { get; set; }
    public string? NotificationAccentLow { get; set; }
    public string? NotificationAccentMedium { get; set; }
    public string? NotificationAccentHigh { get; set; }
    public string? NotificationAccentCritical { get; set; }

    // ── Voice input ──────────────────────────────────────────────────────────
    public bool VoiceInputEnabled { get; set; }
    public string VoiceSttEngine { get; set; } = "Whisper";
    public int VoiceHotkeyModifiers { get; set; }
    public string VoiceHotkeyKey { get; set; } = string.Empty;
    public string? VoiceContextPrompt { get; set; }
    public string? VoiceModelOverride { get; set; }
    public string? VoiceMicrophoneDevice { get; set; }
    public bool VoiceIncludeStatus { get; set; }
    public bool VoiceIncludeNavRoute { get; set; }
    public bool VoiceIncludeMarket { get; set; }
    public bool VoiceIncludeOutfitting { get; set; }
    public bool VoiceIncludeShipyard { get; set; }
    public bool VoiceIncludeShipLocker { get; set; }
    public bool VoiceIncludeModulesInfo { get; set; }
    public string? VoiceSessionKeys { get; set; }
    public string VoiceTtsVoiceMode { get; set; } = "SystemDefault";
    public string? VoiceTtsVoiceOverride { get; set; }
    public bool VoiceAudioCuesEnabled { get; set; } = true;
    public int VoiceMaxRecordingSeconds { get; set; } = 30;
    public int VoiceMinRecordingMs { get; set; } = 300;
    public string VoicePttMode { get; set; } = "Toggle";

    // ── Voice overlay ────────────────────────────────────────────────────────
    public bool   VoiceOverlayEnabled { get; set; } = true;
    public double VoiceOverlayOpacity { get; set; } = 0.85;
    public double VoiceOverlayScale { get; set; } = 1.0;
    public double? VoiceOverlayLeft { get; set; }
    public double? VoiceOverlayTop { get; set; }
    public string? VoiceOverlayListeningColor { get; set; }
    public string? VoiceOverlayProcessingColor { get; set; }

    // ── Conversation history (Phase 7B) ──────────────────────────────────────
    public int ConversationHistoryMaxTurns { get; set; } = 20;
    public int ConversationHistoryMaxAgeHours { get; set; } = 2;
}
