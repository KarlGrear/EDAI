using System.Text.Json;
using EDAI.Core.Models;
using EDAI.Core.Pipeline;

namespace EDAI.Tests.Pipeline;

public sealed class PresetImportServiceTests : IDisposable
{
    private readonly string _presetsDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
    private readonly Mock<IConfigExportService> _exportSvc = new();
    private readonly Mock<IEventConfigurationRepository> _configRepo = new();
    private readonly Mock<ICategoryRepository> _categoryRepo = new();

    public PresetImportServiceTests() => Directory.CreateDirectory(_presetsDir);

    public void Dispose()
    {
        if (Directory.Exists(_presetsDir))
            Directory.Delete(_presetsDir, recursive: true);
    }

    private PresetImportService MakeService() =>
        new(_exportSvc.Object, _configRepo.Object, _categoryRepo.Object, _presetsDir);

    // ── ScanAsync ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task ScanAsync_NonExistentDirectory_ReturnsEmptyLists()
    {
        var svc = new PresetImportService(
            _exportSvc.Object, _configRepo.Object, _categoryRepo.Object,
            Path.Combine(Path.GetTempPath(), "does-not-exist-" + Guid.NewGuid()));

        var (newConfigs, updatedConfigs) = await svc.ScanAsync();

        Assert.Empty(newConfigs);
        Assert.Empty(updatedConfigs);
    }

    [Fact]
    public async Task ScanAsync_EmptyDirectory_ReturnsEmptyLists()
    {
        var (newConfigs, updatedConfigs) = await MakeService().ScanAsync();

        Assert.Empty(newConfigs);
        Assert.Empty(updatedConfigs);
    }

    [Fact]
    public async Task ScanAsync_WithNewPresetFile_AddsToNewConfigs()
    {
        var pipelineId = Guid.NewGuid();
        var payload    = MakePayload(pipelineId);

        WritePresetFile("test.edai.json");
        _exportSvc.Setup(s => s.Deserialize(It.IsAny<string>()))
                  .Returns((true, null, payload));
        _configRepo.Setup(r => r.GetByPipelineIdAsync(pipelineId))
                   .ReturnsAsync((EventConfigurationModel?)null);

        var (newConfigs, updatedConfigs) = await MakeService().ScanAsync();

        Assert.Single(newConfigs);
        Assert.Equal(pipelineId, newConfigs[0].Payload.PipelineId);
        Assert.Null(newConfigs[0].ExistingId);
        Assert.Empty(updatedConfigs);
    }

    [Fact]
    public async Task ScanAsync_WithExistingUpToDatePreset_IsSkipped()
    {
        var pipelineId = Guid.NewGuid();
        var modified   = new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc);
        var payload    = MakePayload(pipelineId, modified);

        var existing   = new EventConfigurationModel { Id = 5, Title = "T", LastModified = modified };

        WritePresetFile("test.edai.json");
        _exportSvc.Setup(s => s.Deserialize(It.IsAny<string>()))
                  .Returns((true, null, payload));
        _configRepo.Setup(r => r.GetByPipelineIdAsync(pipelineId))
                   .ReturnsAsync(existing);

        var (newConfigs, updatedConfigs) = await MakeService().ScanAsync();

        Assert.Empty(newConfigs);
        Assert.Empty(updatedConfigs);
    }

    [Fact]
    public async Task ScanAsync_WithNewerPresetFile_AddsToUpdatedConfigs()
    {
        var pipelineId  = Guid.NewGuid();
        var dbModified  = new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc);
        var newModified = new DateTime(2026, 1, 20, 0, 0, 0, DateTimeKind.Utc);

        var payload  = MakePayload(pipelineId, newModified);
        var existing = new EventConfigurationModel { Id = 7, Title = "T", LastModified = dbModified };

        WritePresetFile("test.edai.json");
        _exportSvc.Setup(s => s.Deserialize(It.IsAny<string>()))
                  .Returns((true, null, payload));
        _configRepo.Setup(r => r.GetByPipelineIdAsync(pipelineId))
                   .ReturnsAsync(existing);

        var (newConfigs, updatedConfigs) = await MakeService().ScanAsync();

        Assert.Empty(newConfigs);
        Assert.Single(updatedConfigs);
        Assert.Equal(7, updatedConfigs[0].ExistingId);
    }

    [Fact]
    public async Task ScanAsync_InvalidPresetFile_IsSkipped()
    {
        WritePresetFile("bad.edai.json");
        _exportSvc.Setup(s => s.Deserialize(It.IsAny<string>()))
                  .Returns((false, "bad file", (ConfigExportPayload?)null));

        var (newConfigs, updatedConfigs) = await MakeService().ScanAsync();

        Assert.Empty(newConfigs);
        Assert.Empty(updatedConfigs);
    }

    // ── ApplyAsync ────────────────────────────────────────────────────────────

    [Fact]
    public async Task ApplyAsync_NewConfig_CallsAddAsync()
    {
        var payload  = MakePayload(Guid.NewGuid());
        var added    = new EventConfigurationModel { Id = 99, Title = payload.Title };

        _categoryRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<CategoryModel>());
        _configRepo.Setup(r => r.AddAsync(It.IsAny<EventConfigurationModel>())).ReturnsAsync(added);

        var result = await MakeService().ApplyAsync(payload, existingId: null);

        _configRepo.Verify(r => r.AddAsync(It.IsAny<EventConfigurationModel>()), Times.Once);
        _configRepo.Verify(r => r.UpdateAsync(It.IsAny<EventConfigurationModel>()), Times.Never);
        Assert.Equal(99, result.Id);
    }

    [Fact]
    public async Task ApplyAsync_ExistingConfig_CallsUpdateAsync()
    {
        var payload  = MakePayload(Guid.NewGuid());
        var existing = new EventConfigurationModel { Id = 5, Title = "Old", IsEnabled = false };

        _categoryRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<CategoryModel>());
        _configRepo.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(existing);
        _configRepo.Setup(r => r.UpdateAsync(It.IsAny<EventConfigurationModel>())).Returns(Task.CompletedTask);

        await MakeService().ApplyAsync(payload, existingId: 5);

        _configRepo.Verify(r => r.UpdateAsync(It.IsAny<EventConfigurationModel>()), Times.Once);
        _configRepo.Verify(r => r.AddAsync(It.IsAny<EventConfigurationModel>()), Times.Never);
    }

    [Fact]
    public async Task ApplyAsync_ExistingConfig_PreservesIsEnabled()
    {
        var payload  = MakePayload(Guid.NewGuid());
        var existing = new EventConfigurationModel { Id = 5, Title = "Old", IsEnabled = false };

        _categoryRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<CategoryModel>());
        _configRepo.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(existing);
        _configRepo.Setup(r => r.UpdateAsync(It.IsAny<EventConfigurationModel>())).Returns(Task.CompletedTask);

        EventConfigurationModel? saved = null;
        _configRepo.Setup(r => r.UpdateAsync(It.IsAny<EventConfigurationModel>()))
                   .Callback<EventConfigurationModel>(m => saved = m)
                   .Returns(Task.CompletedTask);

        await MakeService().ApplyAsync(payload, existingId: 5);

        // Payload.IsEnabled = true, but existing.IsEnabled = false → should keep false
        Assert.False(saved!.IsEnabled);
    }

    [Fact]
    public async Task ApplyAsync_CategoryNotFound_CreatesNewCategory()
    {
        var payloadWithCategory = new ConfigExportPayload
        {
            PipelineId   = Guid.NewGuid(),
            LastModified = DateTime.UtcNow,
            Title        = "Test Config",
            CategoryName = "Navigation",
            TriggerEvent = "FSDJump",
            IsEnabled    = true,
        };

        _categoryRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<CategoryModel>());
        _categoryRepo.Setup(r => r.AddAsync("Navigation"))
                     .ReturnsAsync(new CategoryModel(10, "Navigation"));
        _configRepo.Setup(r => r.AddAsync(It.IsAny<EventConfigurationModel>()))
                   .ReturnsAsync(new EventConfigurationModel { Id = 1, Title = "Test Config" });

        await MakeService().ApplyAsync(payloadWithCategory, existingId: null);

        _categoryRepo.Verify(r => r.AddAsync("Navigation"), Times.Once);
    }

    [Fact]
    public async Task ApplyAsync_CategoryExists_ReusesExistingCategoryId()
    {
        var payloadWithCategory = new ConfigExportPayload
        {
            PipelineId   = Guid.NewGuid(),
            LastModified = DateTime.UtcNow,
            Title        = "Test Config",
            CategoryName = "Navigation",
            TriggerEvent = "FSDJump",
            IsEnabled    = true,
        };

        _categoryRepo.Setup(r => r.GetAllAsync())
                     .ReturnsAsync(new List<CategoryModel> { new(3, "Navigation") });

        EventConfigurationModel? saved = null;
        _configRepo.Setup(r => r.AddAsync(It.IsAny<EventConfigurationModel>()))
                   .Callback<EventConfigurationModel>(m => saved = m)
                   .ReturnsAsync(new EventConfigurationModel { Id = 1, Title = "Test Config" });

        await MakeService().ApplyAsync(payloadWithCategory, existingId: null);

        _categoryRepo.Verify(r => r.AddAsync(It.IsAny<string>()), Times.Never);
        Assert.Equal(3, saved!.CategoryId);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static ConfigExportPayload MakePayload(
        Guid pipelineId,
        DateTime? lastModified = null) =>
        new()
        {
            PipelineId   = pipelineId,
            LastModified = lastModified ?? DateTime.UtcNow,
            Title        = "Test Config",
            TriggerEvent = "FSDJump",
            IsEnabled    = true,
        };

    private void WritePresetFile(string name) =>
        File.WriteAllText(Path.Combine(_presetsDir, name), "{}");
}
