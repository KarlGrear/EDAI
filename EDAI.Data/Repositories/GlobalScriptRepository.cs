using EDAI.Core.Interfaces;
using EDAI.Core.Models;
using EDAI.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace EDAI.Data.Repositories;

public sealed class GlobalScriptRepository : IGlobalScriptRepository
{
    private readonly IDbContextFactory<EdaiDbContext> _factory;

    public GlobalScriptRepository(IDbContextFactory<EdaiDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<List<GlobalScriptModel>> GetAllAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.GlobalScripts
            .OrderBy(g => g.SortOrder).ThenBy(g => g.Id)
            .Select(g => ToModel(g))
            .ToListAsync();
    }

    public async Task<List<GlobalScriptModel>> GetEnabledAsync()
    {
        await using var db = await _factory.CreateDbContextAsync();
        return await db.GlobalScripts
            .Where(g => g.IsEnabled)
            .OrderBy(g => g.SortOrder).ThenBy(g => g.Id)
            .Select(g => ToModel(g))
            .ToListAsync();
    }

    public async Task<GlobalScriptModel?> GetByNameAsync(string name)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var entity = await db.GlobalScripts
            .FirstOrDefaultAsync(g => g.Name == name);
        return entity is null ? null : ToModel(entity);
    }

    public async Task<GlobalScriptModel> AddAsync(GlobalScriptModel model)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var entity = new GlobalScriptEntity
        {
            Name      = model.Name,
            Script    = model.Script,
            IsEnabled = model.IsEnabled,
            SortOrder = model.SortOrder,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };
        db.GlobalScripts.Add(entity);
        await db.SaveChangesAsync();
        model.Id        = entity.Id;
        model.CreatedAt = entity.CreatedAt;
        model.UpdatedAt = entity.UpdatedAt;
        return model;
    }

    public async Task UpdateAsync(GlobalScriptModel model)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var entity = await db.GlobalScripts.FindAsync(model.Id)
            ?? throw new InvalidOperationException($"GlobalScript {model.Id} not found");
        entity.Name      = model.Name;
        entity.Script    = model.Script;
        entity.IsEnabled = model.IsEnabled;
        entity.SortOrder = model.SortOrder;
        entity.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        model.UpdatedAt = entity.UpdatedAt;
    }

    public async Task DeleteAsync(int id)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var entity = await db.GlobalScripts.FindAsync(id);
        if (entity is not null)
        {
            db.GlobalScripts.Remove(entity);
            await db.SaveChangesAsync();
        }
    }

    public async Task UpdateSortOrdersAsync(IEnumerable<(int Id, int SortOrder)> updates)
    {
        await using var db = await _factory.CreateDbContextAsync();
        foreach (var (id, sortOrder) in updates)
        {
            var entity = await db.GlobalScripts.FindAsync(id);
            if (entity is not null) entity.SortOrder = sortOrder;
        }
        await db.SaveChangesAsync();
    }

    private static GlobalScriptModel ToModel(GlobalScriptEntity e) => new()
    {
        Id        = e.Id,
        Name      = e.Name,
        Script    = e.Script,
        IsEnabled = e.IsEnabled,
        SortOrder = e.SortOrder,
        CreatedAt = e.CreatedAt,
        UpdatedAt = e.UpdatedAt,
    };
}
