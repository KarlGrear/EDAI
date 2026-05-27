using EDAI.Core.Models;

namespace EDAI.Core.Interfaces;

public interface ICodeSnippetRepository
{
    Task SeedAsync();
    Task SeedApiSnippetsAsync();
    Task SeedGameInputSnippetsAsync();
    Task<List<CodeSnippetModel>> GetAllAsync();
    Task<CodeSnippetModel> AddAsync(CodeSnippetModel model);
    Task UpdateAsync(CodeSnippetModel model);
    Task UpdateSortOrdersAsync(IEnumerable<CodeSnippetModel> models);
    Task DeleteAsync(int id);
}
