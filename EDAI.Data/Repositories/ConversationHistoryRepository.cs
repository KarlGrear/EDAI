using EDAI.Core.Interfaces;
using EDAI.Core.Models;
using EDAI.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace EDAI.Data.Repositories;

public sealed class ConversationHistoryRepository : IConversationHistoryRepository
{
    private readonly IDbContextFactory<EdaiDbContext> _factory;

    public ConversationHistoryRepository(IDbContextFactory<EdaiDbContext> factory) => _factory = factory;

    public async Task<IReadOnlyList<ConversationHistoryModel>> GetWindowAsync(int maxTurns, int maxAgeHours)
    {
        await using var ctx = await _factory.CreateDbContextAsync();

        var cutoff = DateTime.UtcNow.AddHours(-maxAgeHours);

        // Take the most recent N entries within age limit, then reverse for chronological order
        var entities = await ctx.ConversationHistory
            .Where(h => h.Timestamp >= cutoff)
            .OrderByDescending(h => h.Id)
            .Take(maxTurns)
            .OrderBy(h => h.Id)
            .ToListAsync();

        return entities.Select(ToModel).ToList();
    }

    public async Task AddAsync(ConversationHistoryModel entry)
    {
        await using var ctx = await _factory.CreateDbContextAsync();
        ctx.ConversationHistory.Add(ToEntity(entry));
        await ctx.SaveChangesAsync();
    }

    public async Task ClearAllAsync()
    {
        await using var ctx = await _factory.CreateDbContextAsync();
        await ctx.ConversationHistory.ExecuteDeleteAsync();
    }

    public async Task TrimAsync(int maxTurns, int maxAgeHours)
    {
        await using var ctx = await _factory.CreateDbContextAsync();
        var cutoff = DateTime.UtcNow.AddHours(-maxAgeHours);

        // Delete entries older than max age
        await ctx.ConversationHistory
            .Where(h => h.Timestamp < cutoff)
            .ExecuteDeleteAsync();

        // Keep only the most recent maxTurns rows
        var keepIds = await ctx.ConversationHistory
            .OrderByDescending(h => h.Id)
            .Take(maxTurns)
            .Select(h => h.Id)
            .ToListAsync();

        if (keepIds.Count > 0)
        {
            await ctx.ConversationHistory
                .Where(h => !keepIds.Contains(h.Id))
                .ExecuteDeleteAsync();
        }
    }

    private static ConversationHistoryModel ToModel(ConversationHistoryEntity e) => new()
    {
        Id        = e.Id,
        Role      = e.Role,
        Content   = e.Content,
        Timestamp = e.Timestamp,
    };

    private static ConversationHistoryEntity ToEntity(ConversationHistoryModel m) => new()
    {
        Role      = m.Role,
        Content   = m.Content,
        Timestamp = m.Timestamp == default ? DateTime.UtcNow : m.Timestamp,
    };
}
