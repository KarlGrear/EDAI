using EDAI.Core.Models;

namespace EDAI.Core.Interfaces;

/// <summary>
/// Checks an incoming journal event against all enabled <see cref="EventConfigurationModel"/>
/// records and returns every configuration whose single trigger event type matches.
/// </summary>
public interface ITriggerMatcher
{
    /// <summary>
    /// Returns all enabled configurations whose <c>TriggerEvent</c> equals
    /// <see cref="ParsedJournalEvent.EventType"/> (case-insensitive).
    /// Returns an empty list when no configurations match.
    /// </summary>
    Task<IReadOnlyList<EventConfigurationModel>> FindMatchesAsync(
        ParsedJournalEvent journalEvent,
        CancellationToken cancellationToken = default);
}
