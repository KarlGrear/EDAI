using EDAI.Core.Models;

namespace EDAI.Core.Interfaces;

public interface ICodeSnippetRepository
{
    Task SeedAsync();
    Task SeedApiSnippetsAsync();
    Task SeedGameInputSnippetsAsync();
    Task SeedEventHistorySnippetsAsync();
    Task<List<CodeSnippetModel>> GetAllAsync();
    Task<List<string>> GetCategoriesAsync();
    Task<CodeSnippetModel> AddAsync(CodeSnippetModel model);
    Task UpdateAsync(CodeSnippetModel model);
    Task DeleteAsync(int id);
}
