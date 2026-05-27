namespace EDAI.Tests.Scripting;

public sealed class GlobalScriptPresetServiceTests : IDisposable
{
    private readonly string _presetsDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
    private readonly Mock<IGlobalScriptExportService> _exportSvc = new();
    private readonly Mock<IGlobalScriptRepository>    _scriptRepo = new();

    public GlobalScriptPresetServiceTests() => Directory.CreateDirectory(_presetsDir);

    public void Dispose()
    {
        if (Directory.Exists(_presetsDir))
            Directory.Delete(_presetsDir, recursive: true);
    }

    private GlobalScriptPresetService MakeService() =>
        new(_exportSvc.Object, _scriptRepo.Object, _presetsDir);

    // ── ScanAsync ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task ScanAsync_NonExistentDirectory_ReturnsEmptyLists()
    {
        var svc = new GlobalScriptPresetService(
            _exportSvc.Object, _scriptRepo.Object,
            Path.Combine(Path.GetTempPath(), "does-not-exist-" + Guid.NewGuid()));

        var (newScripts, updatedScripts) = await svc.ScanAsync();

        Assert.Empty(newScripts);
        Assert.Empty(updatedScripts);
    }

    [Fact]
    public async Task ScanAsync_EmptyDirectory_ReturnsEmptyLists()
    {
        var (newScripts, updatedScripts) = await MakeService().ScanAsync();

        Assert.Empty(newScripts);
        Assert.Empty(updatedScripts);
    }

    [Fact]
    public async Task ScanAsync_NewPresetFile_AddsToNewScripts()
    {
        var payload = MakePayload("FormatHelpers");

        WritePresetFile("format-helpers.edai-global.json");
        _exportSvc.Setup(s => s.Deserialize(It.IsAny<string>()))
                  .Returns((true, (string?)null, payload));
        _scriptRepo.Setup(r => r.GetByNameAsync("FormatHelpers"))
                   .ReturnsAsync((GlobalScriptModel?)null);

        var (newScripts, updatedScripts) = await MakeService().ScanAsync();

        Assert.Single(newScripts);
        Assert.Equal("FormatHelpers", newScripts[0].Payload.Name);
        Assert.Null(newScripts[0].ExistingId);
        Assert.Empty(updatedScripts);
    }

    [Fact]
    public async Task ScanAsync_ExistingUpToDatePreset_IsSkipped()
    {
        var modified = new DateTime(2026, 5, 27, 0, 0, 0, DateTimeKind.Utc);
        var payload  = MakePayload("FormatHelpers", modified);
        var existing = new GlobalScriptModel { Id = 3, Name = "FormatHelpers", UpdatedAt = modified };

        WritePresetFile("format-helpers.edai-global.json");
        _exportSvc.Setup(s => s.Deserialize(It.IsAny<string>()))
                  .Returns((true, (string?)null, payload));
        _scriptRepo.Setup(r => r.GetByNameAsync("FormatHelpers"))
                   .ReturnsAsync(existing);

        var (newScripts, updatedScripts) = await MakeService().ScanAsync();

        Assert.Empty(newScripts);
        Assert.Empty(updatedScripts);
    }

    [Fact]
    public async Task ScanAsync_NewerPresetFile_AddsToUpdatedScripts()
    {
        var dbModified   = new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc);
        var newModified  = new DateTime(2026, 5, 27, 0, 0, 0, DateTimeKind.Utc);
        var payload      = MakePayload("FormatHelpers", newModified);
        var existing     = new GlobalScriptModel { Id = 7, Name = "FormatHelpers", UpdatedAt = dbModified };

        WritePresetFile("format-helpers.edai-global.json");
        _exportSvc.Setup(s => s.Deserialize(It.IsAny<string>()))
                  .Returns((true, (string?)null, payload));
        _scriptRepo.Setup(r => r.GetByNameAsync("FormatHelpers"))
                   .ReturnsAsync(existing);

        var (newScripts, updatedScripts) = await MakeService().ScanAsync();

        Assert.Empty(newScripts);
        Assert.Single(updatedScripts);
        Assert.Equal(7, updatedScripts[0].ExistingId);
    }

    [Fact]
    public async Task ScanAsync_InvalidPresetFile_IsSkipped()
    {
        WritePresetFile("bad.edai-global.json");
        _exportSvc.Setup(s => s.Deserialize(It.IsAny<string>()))
                  .Returns((false, "bad file", (GlobalScriptExportPayload?)null));

        var (newScripts, updatedScripts) = await MakeService().ScanAsync();

        Assert.Empty(newScripts);
        Assert.Empty(updatedScripts);
    }

    [Fact]
    public async Task ScanAsync_NonGlobalJsonFilesInDirectory_AreNotScanned()
    {
        // .edai.json file (event config) should not be picked up
        File.WriteAllText(Path.Combine(_presetsDir, "something.edai.json"), "{}");

        var (newScripts, updatedScripts) = await MakeService().ScanAsync();

        _exportSvc.Verify(s => s.Deserialize(It.IsAny<string>()), Times.Never);
        Assert.Empty(newScripts);
        Assert.Empty(updatedScripts);
    }

    // ── ApplyAsync ────────────────────────────────────────────────────────────

    [Fact]
    public async Task ApplyAsync_NewScript_CallsAddAsync()
    {
        var payload = MakePayload("FormatHelpers");
        var added   = new GlobalScriptModel { Id = 99, Name = "FormatHelpers" };

        _scriptRepo.Setup(r => r.AddAsync(It.IsAny<GlobalScriptModel>())).ReturnsAsync(added);

        var result = await MakeService().ApplyAsync(payload, existingId: null);

        _scriptRepo.Verify(r => r.AddAsync(It.IsAny<GlobalScriptModel>()), Times.Once);
        _scriptRepo.Verify(r => r.UpdateAsync(It.IsAny<GlobalScriptModel>()), Times.Never);
        Assert.Equal(99, result.Id);
    }

    [Fact]
    public async Task ApplyAsync_NewScript_IsDisabledByDefault()
    {
        var payload = MakePayload("FormatHelpers");

        GlobalScriptModel? saved = null;
        _scriptRepo.Setup(r => r.AddAsync(It.IsAny<GlobalScriptModel>()))
                   .Callback<GlobalScriptModel>(m => saved = m)
                   .ReturnsAsync(new GlobalScriptModel { Id = 1, Name = "FormatHelpers" });

        await MakeService().ApplyAsync(payload, existingId: null);

        Assert.False(saved!.IsEnabled);
    }

    [Fact]
    public async Task ApplyAsync_ExistingScript_CallsUpdateAsync()
    {
        var payload  = MakePayload("FormatHelpers");
        var existing = new GlobalScriptModel { Id = 5, Name = "FormatHelpers", IsEnabled = true };

        _scriptRepo.Setup(r => r.GetByNameAsync("FormatHelpers")).ReturnsAsync(existing);
        _scriptRepo.Setup(r => r.UpdateAsync(It.IsAny<GlobalScriptModel>())).Returns(Task.CompletedTask);

        await MakeService().ApplyAsync(payload, existingId: 5);

        _scriptRepo.Verify(r => r.UpdateAsync(It.IsAny<GlobalScriptModel>()), Times.Once);
        _scriptRepo.Verify(r => r.AddAsync(It.IsAny<GlobalScriptModel>()), Times.Never);
    }

    [Fact]
    public async Task ApplyAsync_ExistingScript_PreservesIsEnabled()
    {
        var payload  = MakePayload("FormatHelpers");
        var existing = new GlobalScriptModel { Id = 5, Name = "FormatHelpers", IsEnabled = false };

        _scriptRepo.Setup(r => r.GetByNameAsync("FormatHelpers")).ReturnsAsync(existing);

        GlobalScriptModel? saved = null;
        _scriptRepo.Setup(r => r.UpdateAsync(It.IsAny<GlobalScriptModel>()))
                   .Callback<GlobalScriptModel>(m => saved = m)
                   .Returns(Task.CompletedTask);

        await MakeService().ApplyAsync(payload, existingId: 5);

        // Payload.IsEnabled = true, existing.IsEnabled = false → should keep false
        Assert.False(saved!.IsEnabled);
    }

    [Fact]
    public async Task ApplyAsync_ExistingScript_UpdatesSource()
    {
        var payload  = MakePayload("FormatHelpers", source: "public static class FormatHelpers { }");
        var existing = new GlobalScriptModel { Id = 5, Name = "FormatHelpers", Script = "old source", IsEnabled = true };

        _scriptRepo.Setup(r => r.GetByNameAsync("FormatHelpers")).ReturnsAsync(existing);

        GlobalScriptModel? saved = null;
        _scriptRepo.Setup(r => r.UpdateAsync(It.IsAny<GlobalScriptModel>()))
                   .Callback<GlobalScriptModel>(m => saved = m)
                   .Returns(Task.CompletedTask);

        await MakeService().ApplyAsync(payload, existingId: 5);

        Assert.Equal("public static class FormatHelpers { }", saved!.Script);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static GlobalScriptExportPayload MakePayload(
        string name,
        DateTime? lastModified = null,
        string source = "") =>
        new()
        {
            Name         = name,
            Source       = source,
            IsEnabled    = true,
            LastModified = lastModified ?? DateTime.UtcNow,
        };

    private void WritePresetFile(string name) =>
        File.WriteAllText(Path.Combine(_presetsDir, name), "{}");
}
