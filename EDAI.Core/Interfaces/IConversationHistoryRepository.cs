using EDAI.Core.Models;

namespace EDAI.Core.Interfaces;

public interface IConversationHistoryRepository
{
    /// <summary>
    /// Returns recent history entries within the configured window (max turns + max age).
    /// Entries are ordered oldest-first so they read naturally as a conversation.
    /// </summary>
    Task<IReadOnlyList<ConversationHistoryModel>> GetWindowAsync(int maxTurns, int maxAgeHours);

    Task AddAsync(ConversationHistoryModel entry);

    Task ClearAllAsync();

    Task TrimAsync(int maxTurns, int maxAgeHours);
}
