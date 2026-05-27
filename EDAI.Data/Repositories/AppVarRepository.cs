using EDAI.Core.Interfaces;
using EDAI.Core.Models;
using EDAI.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace EDAI.Data.Repositories;

public sealed class AppVarRepository : IAppVarRepository
{
    private readonly IDbContextFactory<EdaiDbContext> _factory;

    private static readonly (string Key, string Description, bool IsSecret)[] SystemEntries =
    [
        ("SPANSH_API_KEY",       "Spansh API key (not required for most endpoints)",    true),
        ("EDSM_API_KEY",         "EDSM API key (required for commander endpoints)",     true),
        ("EDSM_COMMANDER_NAME",  "Your EDSM commander name",                            false),
        ("INARA_API_KEY",        "Your Inara API key",                                  true),
    ];

    public AppVarRepository(IDbContextFactory<EdaiDbContext> factory) => _factory = factory;

    public async Task SeedSystemEntriesAsync()
    {
        await using var ctx = await _factory.CreateDbContextAsync();

        foreach (var (key, description, isSecret) in SystemEntries)
        {
            bool exists = await ctx.AppVars.AnyAsync(a => a.Key == key);
            if (!exists)
            {
                ctx.AppVars.Add(new AppVarEntity
                {
                    Key         = key,
                    Description = description,
                    IsSecret    = isSecret,
                    IsSystem    = true,
                });
            }
        }

        await ctx.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<AppVarModel>> GetAllAsync()
    {
        await using var ctx = await _factory.CreateDbContextAsync();
        var entities = await ctx.AppVars.OrderBy(a => a.Key).ToListAsync();
        return entities.Select(ToModel).ToList();
    }

    public async Task<AppVarModel?> GetByKeyAsync(string key)
    {
        await using var ctx = await _factory.CreateDbContextAsync();
        var entity = await ctx.AppVars.FirstOrDefaultAsync(a => a.Key == key);
        return entity is not null ? ToModel(entity) : null;
    }

    public async Task<AppVarModel> AddAsync(AppVarModel model)
    {
        await using var ctx = await _factory.CreateDbContextAsync();
        var entity = ToEntity(model);
        ctx.AppVars.Add(entity);
        await ctx.SaveChangesAsync();
        return ToModel(entity);
    }

    public async Task UpdateAsync(AppVarModel model)
    {
        await using var ctx = await _factory.CreateDbContextAsync();
        var entity = await ctx.AppVars.FindAsync(model.Id)
            ?? throw new InvalidOperationException($"AppVar {model.Id} not found.");
        entity.Key         = model.Key;
        entity.Description = model.Description;
        entity.IsSecret    = model.IsSecret;
        // System entries: key/isSecret/isSystem are locked — only value editable
        if (!entity.IsSystem) entity.IsSystem = model.IsSystem;
        entity.ValueEncrypted = model.IsSecret
            ? DpapiHelper.Encrypt(model.Value)
            : model.Value;
        await ctx.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        await using var ctx = await _factory.CreateDbContextAsync();
        var entity = await ctx.AppVars.FindAsync(id);
        if (entity is not null && !entity.IsSystem)
        {
            ctx.AppVars.Remove(entity);
            await ctx.SaveChangesAsync();
        }
    }

    private static AppVarModel ToModel(AppVarEntity e) => new()
    {
        Id          = e.Id,
        Key         = e.Key,
        Value       = e.IsSecret ? DpapiHelper.Decrypt(e.ValueEncrypted) : e.ValueEncrypted,
        Description = e.Description,
        IsSecret    = e.IsSecret,
        IsSystem    = e.IsSystem,
    };

    private static AppVarEntity ToEntity(AppVarModel m) => new()
    {
        Key           = m.Key,
        ValueEncrypted = m.IsSecret ? DpapiHelper.Encrypt(m.Value) : m.Value,
        Description   = m.Description,
        IsSecret      = m.IsSecret,
        IsSystem      = m.IsSystem,
    };
}
