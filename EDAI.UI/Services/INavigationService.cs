namespace EDAI.UI.Services;

public interface INavigationService
{
    void ShowSettings(Action? onClosed = null);
    void ShowEventConfigurations();
    void ShowEventConfigEdit(int? configId, Action? onClosed = null);
    void ShowCategoryManagement(Action? onClosed = null);
    void ShowTest(int? configId = null);
    void ShowScriptDesigner();
    void ShowTheme();
    void ShowAbout();
    void ShowTerms();
    void ShowHistory(DateTime? scrollToTimestamp = null, string? scrollToEventType = null);
}
