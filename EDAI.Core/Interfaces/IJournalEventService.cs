namespace EDAI.Core.Interfaces;

public interface IJournalEventService
{
    /// <summary>
    /// Returns all known journal event names sorted alphabetically.
    /// Loaded from Data/journal_events.json next to the executable;
    /// users can edit that file to add new events before an app update arrives.
    /// </summary>
    IReadOnlyList<string> GetEventNames();
}
