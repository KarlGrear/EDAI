using System.Text.Json;
using EDAI.Core.Interfaces;
using EDAI.Core.Models;
using EDAI.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace EDAI.Data.Repositories;

public sealed class SettingsRepository : ISettingsRepository
{
    private readonly IDbContextFactory<EdaiDbContext> _factory;

    public SettingsRepository(IDbContextFactory<EdaiDbContext> factory) => _factory = factory;

    public async Task<SettingsModel> GetAsync()
    {
        await using var context = await _factory.CreateDbContextAsync();

        var entity = await context.Settings.FirstOrDefaultAsync();
        if (entity is null)
        {
            entity = new SettingEntity();
            context.Settings.Add(entity);
            await context.SaveChangesAsync();
        }

        return ToModel(entity);
    }

    public async Task SaveAsync(SettingsModel settings)
    {
        await using var context = await _factory.CreateDbContextAsync();

        var entity = await context.Settings.FirstOrDefaultAsync();
        if (entity is null)
        {
            entity = new SettingEntity();
            context.Settings.Add(entity);
        }

        ApplyToEntity(settings, entity);
        await context.SaveChangesAsync();
    }

    // -------------------------------------------------------------------------
    // Mapping
    // -------------------------------------------------------------------------

    private static SettingsModel ToModel(SettingEntity e) => new()
    {
        OpenAiApiKey             = DpapiHelper.Decrypt(e.OpenAiApiKeyEncrypted),
        ClaudeApiKey             = DpapiHelper.Decrypt(e.ClaudeApiKeyEncrypted),
        GeminiApiKey             = DpapiHelper.Decrypt(e.GeminiApiKeyEncrypted),
        OpenAiModel              = e.OpenAiModel,
        SystemPersona            = e.SystemPersona ?? SettingsModel.DefaultSystemPersona,
        TtsVoiceName             = e.TtsVoiceName,
        TtsEnabled               = e.TtsEnabled,
        AlwaysOnTop              = e.AlwaysOnTop,
        ShowSplashScreen         = e.ShowSplashScreen,
        TrayNotificationsEnabled = e.TrayNotificationsEnabled,
        Theme                    = e.Theme,
        PrimaryColor             = e.PrimaryColor,
        CustomBackgroundColor    = e.CustomBackgroundColor,
        CustomForegroundColor    = e.CustomForegroundColor,
        ToolbarBackground        = e.ToolbarBackground,
        ToolbarForeground        = e.ToolbarForeground,
        ButtonBackground         = e.ButtonBackground,
        ButtonForeground         = e.ButtonForeground,
        ControlBackground        = e.ControlBackground,
        ControlHoverBackground   = e.ControlHoverBackground,
        ControlBorderColor       = e.ControlBorderColor,
        TtsProvider              = e.TtsProvider,
        EdgeTtsLanguage          = e.EdgeTtsLanguage ?? "en-US",
        EdgeTtsVoice             = e.EdgeTtsVoice    ?? "en-US-AvaNeural",
        EdgeTtsRate              = e.EdgeTtsRate,
        EdgeTtsPitch             = e.EdgeTtsPitch,
        FontFamily               = e.FontFamily,
        FontSize                 = e.FontSize,
        WindowWidth              = e.WindowWidth,
        WindowHeight             = e.WindowHeight,
        WindowLeft               = e.WindowLeft,
        WindowTop                = e.WindowTop,
        IsMaximized              = e.IsMaximized,
        JournalPath              = e.JournalPath ?? SettingsModel.DefaultJournalPath,
        MinimizeToTray           = e.MinimizeToTray,
        TestWindowLeft           = e.TestWindowLeft,
        TestWindowTop            = e.TestWindowTop,
        TestWindowWidth          = e.TestWindowWidth > 0 ? e.TestWindowWidth  : 900,
        TestWindowHeight         = e.TestWindowHeight > 0 ? e.TestWindowHeight : 680,
        ScriptDesignerLeft       = e.ScriptDesignerLeft,
        ScriptDesignerTop        = e.ScriptDesignerTop,
        ScriptDesignerWidth      = e.ScriptDesignerWidth > 0 ? e.ScriptDesignerWidth  : 960,
        ScriptDesignerHeight     = e.ScriptDesignerHeight > 0 ? e.ScriptDesignerHeight : 700,
        SnippetBrowserLeft       = e.SnippetBrowserLeft,
        SnippetBrowserTop        = e.SnippetBrowserTop,
        SnippetBrowserWidth      = e.SnippetBrowserWidth > 0 ? e.SnippetBrowserWidth  : 520,
        SnippetBrowserHeight     = e.SnippetBrowserHeight > 0 ? e.SnippetBrowserHeight : 680,
        SnippetManagerLeft       = e.SnippetManagerLeft,
        SnippetManagerTop        = e.SnippetManagerTop,
        SnippetManagerWidth      = e.SnippetManagerWidth > 0 ? e.SnippetManagerWidth  : 900,
        SnippetManagerHeight     = e.SnippetManagerHeight > 0 ? e.SnippetManagerHeight : 700,
        ThemeWindowLeft          = e.ThemeWindowLeft,
        ThemeWindowTop           = e.ThemeWindowTop,
        ThemeWindowWidth         = e.ThemeWindowWidth > 0 ? e.ThemeWindowWidth : 900,
        ThemeWindowHeight        = e.ThemeWindowHeight > 0 ? e.ThemeWindowHeight : 700,
        SettingsWindowLeft       = e.SettingsWindowLeft,
        SettingsWindowTop        = e.SettingsWindowTop,
        SettingsWindowWidth      = e.SettingsWindowWidth > 0 ? e.SettingsWindowWidth : 960,
        SettingsWindowHeight     = e.SettingsWindowHeight > 0 ? e.SettingsWindowHeight : 840,
        HistoryWindowLeft        = e.HistoryWindowLeft,
        HistoryWindowTop         = e.HistoryWindowTop,
        HistoryWindowWidth       = e.HistoryWindowWidth > 0 ? e.HistoryWindowWidth : 700,
        HistoryWindowHeight      = e.HistoryWindowHeight > 0 ? e.HistoryWindowHeight : 640,
        EventConfigSelectionWindowLeft    = e.EventConfigSelectionWindowLeft,
        EventConfigSelectionWindowTop     = e.EventConfigSelectionWindowTop,
        EventConfigSelectionWindowWidth   = e.EventConfigSelectionWindowWidth > 0 ? e.EventConfigSelectionWindowWidth : 860,
        EventConfigSelectionWindowHeight  = e.EventConfigSelectionWindowHeight > 0 ? e.EventConfigSelectionWindowHeight : 700,
        ScriptingAllowFileSystem       = e.ScriptingAllowFileSystem,
        ScriptingAllowNetwork          = e.ScriptingAllowNetwork,
        ScriptingAllowProcessExecution = e.ScriptingAllowProcessExecution,
        ScriptingAllowReflection       = e.ScriptingAllowReflection,
        ScriptingAllowGameInput        = e.ScriptingAllowGameInput,
        GameInputWaitMultiplier        = Enum.TryParse<GameInputWaitMultiplier>(e.GameInputWaitMultiplier, out var giwm) ? giwm : GameInputWaitMultiplier.Normal,
        PresetsImported              = e.PresetsImported,
        ResponseLogRetentionLimit    = e.ResponseLogRetentionLimit > 0 ? e.ResponseLogRetentionLimit : 500,
        PresetAutoImportEnabled      = e.PresetAutoImportEnabled,
        PresetNewConfigBehavior      = Enum.TryParse<PresetImportBehavior>(e.PresetNewConfigBehavior, out var pnb)      ? pnb : PresetImportBehavior.Prompt,
        PresetUpdatedConfigBehavior  = Enum.TryParse<PresetImportBehavior>(e.PresetUpdatedConfigBehavior, out var pub) ? pub : PresetImportBehavior.Prompt,
        TermsAccepted                = e.TermsAccepted,
        TermsAcceptedAt              = e.TermsAcceptedAt,
        SyntaxComment        = e.SyntaxComment,
        SyntaxString         = e.SyntaxString,
        SyntaxKeyword        = e.SyntaxKeyword,
        SyntaxTypeKeyword    = e.SyntaxTypeKeyword,
        SyntaxContextKeyword = e.SyntaxContextKeyword,
        SyntaxModifier       = e.SyntaxModifier,
        SyntaxMethod         = e.SyntaxMethod,
        SyntaxNumber         = e.SyntaxNumber,
        SyntaxPreprocessor   = e.SyntaxPreprocessor,
        SyntaxIdentifier     = e.SyntaxIdentifier,
        SyntaxLineNumber     = e.SyntaxLineNumber,
        SyntaxBracketMatch   = e.SyntaxBracketMatch,

        // Notification overlay
        NotificationOverlayEnabled  = e.NotificationOverlayEnabled,
        NotificationOpacity         = e.NotificationOpacity > 0 ? e.NotificationOpacity : 0.85,
        NotificationDisplayDuration = e.NotificationDisplayDuration > 0 ? e.NotificationDisplayDuration : 8,
        NotificationFadeDuration    = e.NotificationFadeDuration > 0 ? e.NotificationFadeDuration : 600,
        NotificationMaxStack        = e.NotificationMaxStack > 0 ? e.NotificationMaxStack : 5,
        NotificationWidth           = e.NotificationWidth > 0 ? e.NotificationWidth : 380,
        NotificationOverlayLeft     = e.NotificationOverlayLeft,
        NotificationOverlayTop      = e.NotificationOverlayTop,
        NotificationScreen          = e.NotificationScreen,
        NotificationBackground      = e.NotificationBackground,
        NotificationTitleColor      = e.NotificationTitleColor,
        NotificationBodyColor       = e.NotificationBodyColor,
        NotificationBorderColor     = e.NotificationBorderColor,
        NotificationAccentLow       = e.NotificationAccentLow,
        NotificationAccentMedium    = e.NotificationAccentMedium,
        NotificationAccentHigh      = e.NotificationAccentHigh,
        NotificationAccentCritical  = e.NotificationAccentCritical,

        // Voice input
        VoiceInputEnabled       = e.VoiceInputEnabled,
        VoiceSttEngine          = e.VoiceSttEngine,
        VoiceHotkeyModifiers    = e.VoiceHotkeyModifiers,
        VoiceHotkeyKey          = e.VoiceHotkeyKey,
        VoiceContextPrompt      = e.VoiceContextPrompt ?? SettingsModel.DefaultVoiceContextPrompt,
        VoiceModelOverride      = e.VoiceModelOverride,
        VoiceMicrophoneDevice   = e.VoiceMicrophoneDevice,
        VoiceIncludeStatus      = e.VoiceIncludeStatus,
        VoiceIncludeNavRoute    = e.VoiceIncludeNavRoute,
        VoiceIncludeMarket      = e.VoiceIncludeMarket,
        VoiceIncludeOutfitting  = e.VoiceIncludeOutfitting,
        VoiceIncludeShipyard    = e.VoiceIncludeShipyard,
        VoiceIncludeShipLocker  = e.VoiceIncludeShipLocker,
        VoiceIncludeModulesInfo = e.VoiceIncludeModulesInfo,
        VoiceSessionKeys        = ParseStringList(e.VoiceSessionKeys),
        VoiceTtsVoiceMode       = Enum.TryParse<TtsVoiceMode>(e.VoiceTtsVoiceMode, out var vtvm) ? vtvm : TtsVoiceMode.SystemDefault,
        VoiceTtsVoiceOverride   = e.VoiceTtsVoiceOverride,
        VoiceAudioCuesEnabled   = e.VoiceAudioCuesEnabled,
        VoiceMaxRecordingSeconds = e.VoiceMaxRecordingSeconds > 0 ? e.VoiceMaxRecordingSeconds : 30,
        VoiceMinRecordingMs     = e.VoiceMinRecordingMs > 0 ? e.VoiceMinRecordingMs : 300,
        VoicePttMode            = Enum.TryParse<VoicePttMode>(e.VoicePttMode, out var vptm) ? vptm : VoicePttMode.Toggle,

        // Voice overlay
        VoiceOverlayEnabled         = e.VoiceOverlayEnabled,
        VoiceOverlayOpacity         = e.VoiceOverlayOpacity > 0 ? e.VoiceOverlayOpacity : 0.85,
        VoiceOverlayScale           = e.VoiceOverlayScale > 0 ? e.VoiceOverlayScale : 1.0,
        VoiceOverlayLeft            = e.VoiceOverlayLeft,
        VoiceOverlayTop             = e.VoiceOverlayTop,
        VoiceOverlayListeningColor  = e.VoiceOverlayListeningColor,
        VoiceOverlayProcessingColor = e.VoiceOverlayProcessingColor,

        // Conversation history
        ConversationHistoryMaxTurns    = e.ConversationHistoryMaxTurns > 0 ? e.ConversationHistoryMaxTurns : 20,
        ConversationHistoryMaxAgeHours = e.ConversationHistoryMaxAgeHours > 0 ? e.ConversationHistoryMaxAgeHours : 2,
    };

    private static void ApplyToEntity(SettingsModel m, SettingEntity e)
    {
        e.OpenAiApiKeyEncrypted  = DpapiHelper.Encrypt(m.OpenAiApiKey);
        e.ClaudeApiKeyEncrypted  = DpapiHelper.Encrypt(m.ClaudeApiKey);
        e.GeminiApiKeyEncrypted  = DpapiHelper.Encrypt(m.GeminiApiKey);
        e.OpenAiModel            = m.OpenAiModel;
        e.SystemPersona          = m.SystemPersona;
        e.TtsVoiceName           = m.TtsVoiceName;
        e.TtsEnabled             = m.TtsEnabled;
        e.AlwaysOnTop            = m.AlwaysOnTop;
        e.ShowSplashScreen       = m.ShowSplashScreen;
        e.TrayNotificationsEnabled = m.TrayNotificationsEnabled;
        e.Theme                  = m.Theme;
        e.PrimaryColor           = m.PrimaryColor;
        e.CustomBackgroundColor  = m.CustomBackgroundColor;
        e.CustomForegroundColor  = m.CustomForegroundColor;
        e.ToolbarBackground      = m.ToolbarBackground;
        e.ToolbarForeground      = m.ToolbarForeground;
        e.ButtonBackground       = m.ButtonBackground;
        e.ButtonForeground       = m.ButtonForeground;
        e.ControlBackground      = m.ControlBackground;
        e.ControlHoverBackground = m.ControlHoverBackground;
        e.ControlBorderColor     = m.ControlBorderColor;
        e.TtsProvider            = m.TtsProvider;
        e.EdgeTtsLanguage        = m.EdgeTtsLanguage;
        e.EdgeTtsVoice           = m.EdgeTtsVoice;
        e.EdgeTtsRate            = m.EdgeTtsRate;
        e.EdgeTtsPitch           = m.EdgeTtsPitch;
        e.FontFamily             = m.FontFamily;
        e.FontSize               = m.FontSize;
        e.WindowWidth            = m.WindowWidth;
        e.WindowHeight           = m.WindowHeight;
        e.WindowLeft             = m.WindowLeft;
        e.WindowTop              = m.WindowTop;
        e.IsMaximized            = m.IsMaximized;
        e.JournalPath            = m.JournalPath;
        e.MinimizeToTray         = m.MinimizeToTray;
        e.TestWindowLeft         = m.TestWindowLeft;
        e.TestWindowTop          = m.TestWindowTop;
        e.TestWindowWidth        = m.TestWindowWidth;
        e.TestWindowHeight       = m.TestWindowHeight;
        e.ScriptDesignerLeft     = m.ScriptDesignerLeft;
        e.ScriptDesignerTop      = m.ScriptDesignerTop;
        e.ScriptDesignerWidth    = m.ScriptDesignerWidth;
        e.ScriptDesignerHeight   = m.ScriptDesignerHeight;
        e.SnippetBrowserLeft     = m.SnippetBrowserLeft;
        e.SnippetBrowserTop      = m.SnippetBrowserTop;
        e.SnippetBrowserWidth    = m.SnippetBrowserWidth;
        e.SnippetBrowserHeight   = m.SnippetBrowserHeight;
        e.SnippetManagerLeft     = m.SnippetManagerLeft;
        e.SnippetManagerTop      = m.SnippetManagerTop;
        e.SnippetManagerWidth    = m.SnippetManagerWidth;
        e.SnippetManagerHeight   = m.SnippetManagerHeight;
        e.ThemeWindowLeft        = m.ThemeWindowLeft;
        e.ThemeWindowTop         = m.ThemeWindowTop;
        e.ThemeWindowWidth       = m.ThemeWindowWidth;
        e.ThemeWindowHeight      = m.ThemeWindowHeight;
        e.SettingsWindowLeft     = m.SettingsWindowLeft;
        e.SettingsWindowTop      = m.SettingsWindowTop;
        e.SettingsWindowWidth    = m.SettingsWindowWidth;
        e.SettingsWindowHeight   = m.SettingsWindowHeight;
        e.HistoryWindowLeft      = m.HistoryWindowLeft;
        e.HistoryWindowTop       = m.HistoryWindowTop;
        e.HistoryWindowWidth     = m.HistoryWindowWidth;
        e.HistoryWindowHeight    = m.HistoryWindowHeight;
        e.EventConfigSelectionWindowLeft  = m.EventConfigSelectionWindowLeft;
        e.EventConfigSelectionWindowTop   = m.EventConfigSelectionWindowTop;
        e.EventConfigSelectionWindowWidth = m.EventConfigSelectionWindowWidth;
        e.EventConfigSelectionWindowHeight = m.EventConfigSelectionWindowHeight;
        e.ScriptingAllowFileSystem       = m.ScriptingAllowFileSystem;
        e.ScriptingAllowNetwork          = m.ScriptingAllowNetwork;
        e.ScriptingAllowProcessExecution = m.ScriptingAllowProcessExecution;
        e.ScriptingAllowReflection       = m.ScriptingAllowReflection;
        e.ScriptingAllowGameInput        = m.ScriptingAllowGameInput;
        e.GameInputWaitMultiplier        = m.GameInputWaitMultiplier.ToString();
        e.PresetsImported              = m.PresetsImported;
        e.ResponseLogRetentionLimit    = m.ResponseLogRetentionLimit > 0 ? m.ResponseLogRetentionLimit : 500;
        e.PresetAutoImportEnabled      = m.PresetAutoImportEnabled;
        e.PresetNewConfigBehavior      = m.PresetNewConfigBehavior.ToString();
        e.PresetUpdatedConfigBehavior  = m.PresetUpdatedConfigBehavior.ToString();
        e.TermsAccepted                = m.TermsAccepted;
        e.TermsAcceptedAt              = m.TermsAcceptedAt;
        e.SyntaxComment        = m.SyntaxComment;
        e.SyntaxString         = m.SyntaxString;
        e.SyntaxKeyword        = m.SyntaxKeyword;
        e.SyntaxTypeKeyword    = m.SyntaxTypeKeyword;
        e.SyntaxContextKeyword = m.SyntaxContextKeyword;
        e.SyntaxModifier       = m.SyntaxModifier;
        e.SyntaxMethod         = m.SyntaxMethod;
        e.SyntaxNumber         = m.SyntaxNumber;
        e.SyntaxPreprocessor   = m.SyntaxPreprocessor;
        e.SyntaxIdentifier     = m.SyntaxIdentifier;
        e.SyntaxLineNumber     = m.SyntaxLineNumber;
        e.SyntaxBracketMatch   = m.SyntaxBracketMatch;

        // Notification overlay
        e.NotificationOverlayEnabled  = m.NotificationOverlayEnabled;
        e.NotificationOpacity         = m.NotificationOpacity;
        e.NotificationDisplayDuration = m.NotificationDisplayDuration;
        e.NotificationFadeDuration    = m.NotificationFadeDuration;
        e.NotificationMaxStack        = m.NotificationMaxStack;
        e.NotificationWidth           = m.NotificationWidth;
        e.NotificationOverlayLeft     = m.NotificationOverlayLeft;
        e.NotificationOverlayTop      = m.NotificationOverlayTop;
        e.NotificationScreen          = m.NotificationScreen;
        e.NotificationBackground      = m.NotificationBackground;
        e.NotificationTitleColor      = m.NotificationTitleColor;
        e.NotificationBodyColor       = m.NotificationBodyColor;
        e.NotificationBorderColor     = m.NotificationBorderColor;
        e.NotificationAccentLow       = m.NotificationAccentLow;
        e.NotificationAccentMedium    = m.NotificationAccentMedium;
        e.NotificationAccentHigh      = m.NotificationAccentHigh;
        e.NotificationAccentCritical  = m.NotificationAccentCritical;

        // Voice input
        e.VoiceInputEnabled       = m.VoiceInputEnabled;
        e.VoiceSttEngine          = m.VoiceSttEngine;
        e.VoiceHotkeyModifiers    = m.VoiceHotkeyModifiers;
        e.VoiceHotkeyKey          = m.VoiceHotkeyKey;
        e.VoiceContextPrompt      = m.VoiceContextPrompt;
        e.VoiceModelOverride      = m.VoiceModelOverride;
        e.VoiceMicrophoneDevice   = m.VoiceMicrophoneDevice;
        e.VoiceIncludeStatus      = m.VoiceIncludeStatus;
        e.VoiceIncludeNavRoute    = m.VoiceIncludeNavRoute;
        e.VoiceIncludeMarket      = m.VoiceIncludeMarket;
        e.VoiceIncludeOutfitting  = m.VoiceIncludeOutfitting;
        e.VoiceIncludeShipyard    = m.VoiceIncludeShipyard;
        e.VoiceIncludeShipLocker  = m.VoiceIncludeShipLocker;
        e.VoiceIncludeModulesInfo = m.VoiceIncludeModulesInfo;
        e.VoiceSessionKeys        = SerializeStringList(m.VoiceSessionKeys);
        e.VoiceTtsVoiceMode       = m.VoiceTtsVoiceMode.ToString();
        e.VoiceTtsVoiceOverride   = m.VoiceTtsVoiceOverride;
        e.VoiceAudioCuesEnabled   = m.VoiceAudioCuesEnabled;
        e.VoiceMaxRecordingSeconds = m.VoiceMaxRecordingSeconds;
        e.VoiceMinRecordingMs     = m.VoiceMinRecordingMs;
        e.VoicePttMode            = m.VoicePttMode.ToString();

        // Voice overlay
        e.VoiceOverlayEnabled         = m.VoiceOverlayEnabled;
        e.VoiceOverlayOpacity         = m.VoiceOverlayOpacity;
        e.VoiceOverlayScale           = m.VoiceOverlayScale;
        e.VoiceOverlayLeft            = m.VoiceOverlayLeft;
        e.VoiceOverlayTop             = m.VoiceOverlayTop;
        e.VoiceOverlayListeningColor  = m.VoiceOverlayListeningColor;
        e.VoiceOverlayProcessingColor = m.VoiceOverlayProcessingColor;

        // Conversation history
        e.ConversationHistoryMaxTurns    = m.ConversationHistoryMaxTurns;
        e.ConversationHistoryMaxAgeHours = m.ConversationHistoryMaxAgeHours;
    }

    private static List<string> ParseStringList(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        try { return JsonSerializer.Deserialize<List<string>>(json) ?? []; }
        catch { return []; }
    }

    private static string? SerializeStringList(List<string> list)
        => list.Count == 0 ? null : JsonSerializer.Serialize(list);
}
