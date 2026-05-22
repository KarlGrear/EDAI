using EDAI.Core.Models;

namespace EDAI.Core.Interfaces;

public interface IGlobalScriptRepository
{
    Task<List<GlobalScriptModel>> GetAllAsync();
    Task<List<GlobalScriptModel>> GetEnabledAsync();
    Task<GlobalScriptModel?> GetByNameAsync(string name);
    Task<GlobalScriptModel> AddAsync(GlobalScriptModel model);
    Task UpdateAsync(GlobalScriptModel model);
    Task DeleteAsync(int id);
    Task UpdateSortOrdersAsync(IEnumerable<(int Id, int SortOrder)> updates);
}
