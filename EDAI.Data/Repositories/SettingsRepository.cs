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
            // First run — persist a default row so subsequent saves are updates.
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
        ScriptingAllowFileSystem       = e.ScriptingAllowFileSystem,
        ScriptingAllowNetwork          = e.ScriptingAllowNetwork,
        ScriptingAllowProcessExecution = e.ScriptingAllowProcessExecution,
        ScriptingAllowReflection       = e.ScriptingAllowReflection,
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
    };

    private static void ApplyToEntity(SettingsModel m, SettingEntity e)
    {
        e.OpenAiApiKeyEncrypted  = DpapiHelper.Encrypt(m.OpenAiApiKey);
        e.ClaudeApiKeyEncrypted  = DpapiHelper.Encrypt(m.ClaudeApiKey);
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
        e.ScriptingAllowFileSystem       = m.ScriptingAllowFileSystem;
        e.ScriptingAllowNetwork          = m.ScriptingAllowNetwork;
        e.ScriptingAllowProcessExecution = m.ScriptingAllowProcessExecution;
        e.ScriptingAllowReflection       = m.ScriptingAllowReflection;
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
    }
}
