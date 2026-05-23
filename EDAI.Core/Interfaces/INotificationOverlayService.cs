using EDAI.Core.Models;

namespace EDAI.Core.Interfaces;

public interface INotificationOverlayService
{
    void Initialize();
    void Show(string title, string? body, AnnouncementPriority priority);
    void ShowPreview();
    void ClearPreview();
    void UpdateOverlayOpacity(double opacity);
}
