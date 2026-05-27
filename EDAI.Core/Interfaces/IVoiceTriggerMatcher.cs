using EDAI.Core.Models;

namespace EDAI.Core.Interfaces;

public interface IVoiceTriggerMatcher
{
    /// <summary>
    /// Returns all enabled configs whose TriggerType is Voice or Both and whose
    /// voice patterns match the transcribed text. Returns an empty list if none match.
    /// </summary>
    Task<IReadOnlyList<EventConfigurationModel>> FindVoiceMatchesAsync(
        string transcribedText,
        CancellationToken cancellationToken = default);
}
