using CommunityToolkit.Mvvm.Input;
using EDAI.UI.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace EDAI.Tests.UI.ViewModels;

public sealed class CategoryManagementViewModelTests
{
    private readonly Mock<ICategoryRepository> _repo = new();

    private CategoryManagementViewModel Create() => new(_repo.Object);

    [Fact]
    public async Task LoadAsync_PopulatesCategories()
    {
        _repo.Setup(r => r.GetAllAsync())
             .ReturnsAsync([new CategoryModel(1, "Navigation"), new CategoryModel(2, "Combat")]);

        var vm = Create();
        await vm.LoadAsync();

        Assert.Equal(2, vm.Categories.Count);
        Assert.Contains(vm.Categories, c => c.Name == "Navigation");
        Assert.Contains(vm.Categories, c => c.Name == "Combat");
    }

    [Fact]
    public async Task LoadAsync_ClearsPreviousCategories()
    {
        _repo.SetupSequence(r => r.GetAllAsync())
             .ReturnsAsync([new CategoryModel(1, "Old")])
             .ReturnsAsync([new CategoryModel(2, "New")]);

        var vm = Create();
        await vm.LoadAsync();
        await vm.LoadAsync();

        Assert.Single(vm.Categories);
        Assert.Equal("New", vm.Categories[0].Name);
    }

    [Fact]
    public async Task AddCategory_WithEmptyName_IsNoOp()
    {
        var vm = Create();
        vm.EditName = "   ";

        await vm.AddCategoryCommand.ExecuteAsync(null);

        _repo.Verify(r => r.AddAsync(It.IsAny<string>()), Times.Never);
        Assert.Empty(vm.Categories);
        Assert.Null(vm.ErrorMessage);
    }

    [Fact]
    public async Task AddCategory_WithValidName_AddsToCollectionAndClearsField()
    {
        _repo.Setup(r => r.AddAsync("Navigation"))
             .ReturnsAsync(new CategoryModel(1, "Navigation"));

        var vm = Create();
        vm.EditName = "Navigation";

        await vm.AddCategoryCommand.ExecuteAsync(null);

        Assert.Single(vm.Categories);
        Assert.Equal("Navigation", vm.Categories[0].Name);
        Assert.Equal(string.Empty, vm.EditName);
        Assert.Null(vm.ErrorMessage);
    }

    [Fact]
    public async Task AddCategory_WithDuplicateName_SetsErrorMessage()
    {
        _repo.Setup(r => r.AddAsync("Navigation"))
             .ThrowsAsync(new DbUpdateException("duplicate", new Exception("UNIQUE constraint failed")));

        var vm = Create();
        vm.EditName = "Navigation";

        await vm.AddCategoryCommand.ExecuteAsync(null);

        Assert.NotNull(vm.ErrorMessage);
        Assert.Contains("Navigation", vm.ErrorMessage);
        Assert.Empty(vm.Categories);
    }

    [Fact]
    public async Task RenameCategory_WithNoSelection_IsNoOp()
    {
        var vm = Create();
        vm.EditName = "New Name";

        await vm.RenameCategoryCommand.ExecuteAsync(null);

        _repo.Verify(r => r.RenameAsync(It.IsAny<int>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task RenameCategory_WithDuplicateName_SetsErrorMessage()
    {
        var cat = new CategoryModel(1, "Navigation");
        _repo.Setup(r => r.GetAllAsync()).ReturnsAsync([cat]);
        _repo.Setup(r => r.RenameAsync(1, "Combat"))
             .ThrowsAsync(new DbUpdateException("duplicate", new Exception("UNIQUE constraint failed")));

        var vm = Create();
        await vm.LoadAsync();
        vm.SelectedCategory = cat;
        vm.EditName = "Combat";

        await vm.RenameCategoryCommand.ExecuteAsync(null);

        Assert.NotNull(vm.ErrorMessage);
        Assert.Contains("Combat", vm.ErrorMessage);
        Assert.Equal("Navigation", vm.Categories[0].Name);
    }

    [Fact]
    public async Task DeleteCategory_WhenInUse_SetsErrorMessageAndRetainsItem()
    {
        var cat = new CategoryModel(1, "Navigation");
        _repo.Setup(r => r.GetAllAsync()).ReturnsAsync([cat]);
        _repo.Setup(r => r.IsInUseAsync(1)).ReturnsAsync(true);

        var vm = Create();
        await vm.LoadAsync();
        vm.SelectedCategory = cat;

        await vm.DeleteCategoryCommand.ExecuteAsync(null);

        _repo.Verify(r => r.DeleteAsync(It.IsAny<int>()), Times.Never);
        Assert.Single(vm.Categories);
        Assert.NotNull(vm.ErrorMessage);
    }

    [Fact]
    public async Task DeleteCategory_WhenNotInUse_RemovesFromCollection()
    {
        var cat = new CategoryModel(1, "Navigation");
        _repo.Setup(r => r.GetAllAsync()).ReturnsAsync([cat]);
        _repo.Setup(r => r.IsInUseAsync(1)).ReturnsAsync(false);
        _repo.Setup(r => r.DeleteAsync(1)).Returns(Task.CompletedTask);

        var vm = Create();
        await vm.LoadAsync();
        vm.SelectedCategory = cat;

        await vm.DeleteCategoryCommand.ExecuteAsync(null);

        Assert.Empty(vm.Categories);
        Assert.Null(vm.SelectedCategory);
    }

    [Fact]
    public void SelectedCategory_WhenSet_PopulatesEditName()
    {
        var vm = Create();

        vm.SelectedCategory = new CategoryModel(1, "Navigation");

        Assert.Equal("Navigation", vm.EditName);
    }
}
