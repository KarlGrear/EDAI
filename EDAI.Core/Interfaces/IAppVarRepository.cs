using EDAI.Core.Models;

namespace EDAI.Core.Interfaces;

public interface IAppVarRepository
{
    Task SeedSystemEntriesAsync();

    Task<IReadOnlyList<AppVarModel>> GetAllAsync();

    Task<AppVarModel?> GetByKeyAsync(string key);

    Task<AppVarModel> AddAsync(AppVarModel model);

    Task UpdateAsync(AppVarModel model);

    Task DeleteAsync(int id);
}
