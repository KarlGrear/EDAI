using EDAI.Core.Models;

namespace EDAI.Core.Interfaces;

/// <summary>
/// Coordinates the full AI event pipeline: trigger matching, secondary event collection,
/// prompt building, OpenAI call, response parsing, and output dispatch.
/// One pipeline instance per <see cref="EventConfigurationModel"/> is maintained so that
/// concurrent triggers for the same config are queued and processed in order.
/// </summary>
public interface IPipelineOrchestrator
{
    /// <summary>
    /// Raised whenever a journal event enters the pipeline via either
    /// <see cref="ProcessAsync"/> or <see cref="ProcessWithConfigAsync"/>.
    /// Subscribe to this to update any event-log UI regardless of the source.
    /// </summary>
    event EventHandler<ParsedJournalEvent>? EventReceived;

    /// <summary>
    /// Feeds a parsed journal event into the pipeline.
    /// Matched configurations are enqueued for processing; unmatched events are discarded.
    /// </summary>
    Task ProcessAsync(ParsedJournalEvent journalEvent, CancellationToken cancellationToken = default);

    /// <summary>
    /// Processes a journal event through a specific configuration, bypassing trigger matching.
    /// Used by the test screen to exercise a chosen config directly.
    /// </summary>
    Task ProcessWithConfigAsync(ParsedJournalEvent journalEvent, EventConfigurationModel config, CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs the full pipeline for a specific configuration directly, without enqueueing.
    /// Awaits completion so callers can track when the AI response has been dispatched.
    /// Returns the parsed AI response so callers (e.g. voice input) can save it to
    /// conversation history. Returns null when the pipeline produced no response.
    /// Used by voice input so the Thinking overlay stays visible for the full AI round-trip.
    /// </summary>
    Task<AiResponse?> RunDirectAsync(ParsedJournalEvent journalEvent, EventConfigurationModel config, CancellationToken cancellationToken = default);
}
