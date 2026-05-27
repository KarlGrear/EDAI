using System.Text.Json;

namespace EDAI.Tests.Scripting;

public sealed class GlobalScriptExportServiceTests
{
    private static GlobalScriptExportService MakeService() => new();

    private static GlobalScriptModel FullModel() => new()
    {
        Id        = 1,
        Name      = "FormatHelpers",
        Script    = "public static class FormatHelpers { public static string Credits(long v) => $\"{v:N0} CR\"; }",
        IsEnabled = true,
        SortOrder = 0,
        CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        UpdatedAt = new DateTime(2026, 5, 27, 12, 0, 0, DateTimeKind.Utc),
    };

    // ── Serialize ──────────────────────────────────────────────────────────────

    [Fact]
    public void Serialize_ProducesValidJson()
    {
        var json = MakeService().Serialize(FullModel());
        var doc  = JsonDocument.Parse(json);
        Assert.Equal(JsonValueKind.Object, doc.RootElement.ValueKind);
    }

    [Fact]
    public void Serialize_IncludesVersionMarker()
    {
        var json = MakeService().Serialize(FullModel());
        Assert.Contains("edaiExportVersion", json);
    }

    [Fact]
    public void Serialize_IncludesExportTypeGlobalScript()
    {
        var json = MakeService().Serialize(FullModel());
        Assert.Contains("GlobalScript", json);
    }

    [Fact]
    public void Serialize_IncludesName()
    {
        var json = MakeService().Serialize(FullModel());
        Assert.Contains("FormatHelpers", json);
    }

    [Fact]
    public void Serialize_ExcludesDatabaseOnlyFields()
    {
        var json = MakeService().Serialize(FullModel());
        Assert.DoesNotContain("\"id\":", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"createdAt\":", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"sortOrder\":", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Serialize_WritesIndentedJson()
    {
        var json = MakeService().Serialize(FullModel());
        Assert.Contains("\n", json);
    }

    // ── Deserialize — success ──────────────────────────────────────────────────

    [Fact]
    public void Deserialize_ValidJson_ReturnsSuccess()
    {
        var json = MakeService().Serialize(FullModel());
        var (valid, error, payload) = MakeService().Deserialize(json);

        Assert.True(valid);
        Assert.Null(error);
        Assert.NotNull(payload);
    }

    [Fact]
    public void RoundTrip_PreservesName()
    {
        var json = MakeService().Serialize(FullModel());
        var (_, _, payload) = MakeService().Deserialize(json);
        Assert.Equal("FormatHelpers", payload!.Name);
    }

    [Fact]
    public void RoundTrip_PreservesSource()
    {
        var model = FullModel();
        var json  = MakeService().Serialize(model);
        var (_, _, payload) = MakeService().Deserialize(json);
        Assert.Equal(model.Script, payload!.Source);
    }

    [Fact]
    public void RoundTrip_PreservesIsEnabled()
    {
        var json = MakeService().Serialize(FullModel());
        var (_, _, payload) = MakeService().Deserialize(json);
        Assert.True(payload!.IsEnabled);
    }

    [Fact]
    public void RoundTrip_PreservesLastModified()
    {
        var model = FullModel();
        var json  = MakeService().Serialize(model);
        var (_, _, payload) = MakeService().Deserialize(json);
        Assert.Equal(model.UpdatedAt, payload!.LastModified);
    }

    // ── Deserialize — failure cases ────────────────────────────────────────────

    [Fact]
    public void Deserialize_EmptyString_ReturnsError()
    {
        var (valid, error, payload) = MakeService().Deserialize("");
        Assert.False(valid);
        Assert.NotNull(error);
        Assert.Null(payload);
    }

    [Fact]
    public void Deserialize_WhitespaceOnly_ReturnsError()
    {
        var (valid, error, payload) = MakeService().Deserialize("   ");
        Assert.False(valid);
        Assert.NotNull(error);
        Assert.Null(payload);
    }

    [Fact]
    public void Deserialize_MalformedJson_ReturnsError()
    {
        var (valid, error, payload) = MakeService().Deserialize("{not valid json}");
        Assert.False(valid);
        Assert.NotNull(error);
        Assert.Null(payload);
    }

    [Fact]
    public void Deserialize_EmptyVersionMarker_ReturnsError()
    {
        var json = """{"edaiExportVersion":"","edaiExportType":"GlobalScript","script":{"name":"Foo","source":""}}""";
        var (valid, error, payload) = MakeService().Deserialize(json);
        Assert.False(valid);
        Assert.NotNull(error);
        Assert.Null(payload);
    }

    [Fact]
    public void Deserialize_WrongExportType_ReturnsError()
    {
        var json = """{"edaiExportVersion":"1.0","edaiExportType":"Configuration","script":{"name":"Foo","source":""}}""";
        var (valid, error, payload) = MakeService().Deserialize(json);
        Assert.False(valid);
        Assert.NotNull(error);
        Assert.Null(payload);
    }

    [Fact]
    public void Deserialize_EventConfigFile_RejectsWithTypeError()
    {
        // An event config .edai.json should be rejected because it has the wrong type
        var json = """{"edaiExportVersion":"2.0","configuration":{"title":"Test","triggerEvent":"FSDJump"}}""";
        var (valid, error, payload) = MakeService().Deserialize(json);
        Assert.False(valid);
        Assert.NotNull(error);
        Assert.Null(payload);
    }

    [Fact]
    public void Deserialize_MissingScriptBlock_ReturnsError()
    {
        var json = """{"edaiExportVersion":"1.0","edaiExportType":"GlobalScript"}""";
        var (valid, error, payload) = MakeService().Deserialize(json);
        Assert.False(valid);
        Assert.NotNull(error);
        Assert.Null(payload);
    }

    [Fact]
    public void Deserialize_MissingName_ReturnsError()
    {
        var json = """{"edaiExportVersion":"1.0","edaiExportType":"GlobalScript","script":{"source":"..."}}""";
        var (valid, error, payload) = MakeService().Deserialize(json);
        Assert.False(valid);
        Assert.NotNull(error);
        Assert.Null(payload);
    }

    [Fact]
    public void Deserialize_EmptyName_ReturnsError()
    {
        var json = """{"edaiExportVersion":"1.0","edaiExportType":"GlobalScript","script":{"name":"","source":"..."}}""";
        var (valid, error, payload) = MakeService().Deserialize(json);
        Assert.False(valid);
        Assert.NotNull(error);
        Assert.Null(payload);
    }
}
