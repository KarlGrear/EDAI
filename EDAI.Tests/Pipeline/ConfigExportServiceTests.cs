using System.Text.Json;
using EDAI.Core.Models;
using EDAI.Core.Pipeline;

namespace EDAI.Tests.Pipeline;

public sealed class ConfigExportServiceTests
{
    private static ConfigExportService MakeService() => new();

    private static EventConfigurationModel FullConfig() => new()
    {
        Title            = "Jump Arrival",
        Description      = "Fires on FSD jump",
        CategoryName     = "Navigation",
        IsEnabled        = true,
        TriggerEvent     = "FSDJump",
        ProcessingType   = ScriptProcessingType.Ai,
        Prompt           = "Describe this jump.",
        ModelOverride    = "gpt-4o",
        TriggerTimeoutMs = 5000,
        AiIncludeStatus  = true,
        AiIncludeNavRoute = true,
        AiSessionKeys    = ["lastSystem", "jumpCount"],
        DisplayTitle     = true,
        AnnounceTitle    = true,
        TtsVoiceMode     = TtsVoiceMode.Random,
        TtsVoiceOverride = "en-US-JennyNeural",
        TtsRateBase      = 10,
        TtsRateVariability = 5,
        TtsPitchBase     = -3,
        TtsPitchVariability = 2,
        Priority         = AnnouncementPriority.High,
        ShowOverlayNotification = true,
        PipelineId       = Guid.NewGuid(),
        LastModified     = new DateTime(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc),
    };

    // ── Serialize ──────────────────────────────────────────────────────────────

    [Fact]
    public void Serialize_ProducesValidJson()
    {
        var json = MakeService().Serialize(FullConfig());
        var doc  = JsonDocument.Parse(json); // must not throw
        Assert.Equal(JsonValueKind.Object, doc.RootElement.ValueKind);
    }

    [Fact]
    public void Serialize_IncludesVersionMarker()
    {
        var json = MakeService().Serialize(FullConfig());
        Assert.Contains("edaiExportVersion", json);
    }

    [Fact]
    public void Serialize_IncludesTitleInConfiguration()
    {
        var json = MakeService().Serialize(FullConfig());
        Assert.Contains("Jump Arrival", json);
    }

    [Fact]
    public void Serialize_IncludesTriggerEvent()
    {
        var json = MakeService().Serialize(FullConfig());
        Assert.Contains("FSDJump", json);
    }

    [Fact]
    public void Serialize_ExcludesDatabaseOnlyFields()
    {
        var json = MakeService().Serialize(FullConfig());
        Assert.DoesNotContain("\"id\":", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"categoryId\":", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"createdAt\":", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"updatedAt\":", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Serialize_WritesIndentedJson()
    {
        var json = MakeService().Serialize(FullConfig());
        Assert.Contains("\n", json); // indented output has newlines
    }

    // ── Deserialize — success ──────────────────────────────────────────────────

    [Fact]
    public void Deserialize_ValidJson_ReturnsSuccess()
    {
        var json = MakeService().Serialize(FullConfig());
        var (valid, error, payload) = MakeService().Deserialize(json);

        Assert.True(valid);
        Assert.Null(error);
        Assert.NotNull(payload);
    }

    [Fact]
    public void Deserialize_ValidJson_PayloadTitleMatchesOriginal()
    {
        var original = FullConfig();
        var json = MakeService().Serialize(original);
        var (_, _, payload) = MakeService().Deserialize(json);

        Assert.Equal("Jump Arrival", payload!.Title);
    }

    [Fact]
    public void RoundTrip_PreservesTriggerEvent()
    {
        var json = MakeService().Serialize(FullConfig());
        var (_, _, payload) = MakeService().Deserialize(json);
        Assert.Equal("FSDJump", payload!.TriggerEvent);
    }

    [Fact]
    public void RoundTrip_PreservesProcessingType()
    {
        var json = MakeService().Serialize(FullConfig());
        var (_, _, payload) = MakeService().Deserialize(json);
        Assert.Equal(ScriptProcessingType.Ai, payload!.ProcessingType);
    }

    [Fact]
    public void RoundTrip_PreservesModelOverride()
    {
        var json = MakeService().Serialize(FullConfig());
        var (_, _, payload) = MakeService().Deserialize(json);
        Assert.Equal("gpt-4o", payload!.ModelOverride);
    }

    [Fact]
    public void RoundTrip_PreservesTtsVoiceMode()
    {
        var json = MakeService().Serialize(FullConfig());
        var (_, _, payload) = MakeService().Deserialize(json);
        Assert.Equal(TtsVoiceMode.Random, payload!.TtsVoiceMode);
    }

    [Fact]
    public void RoundTrip_PreservesPriority()
    {
        var json = MakeService().Serialize(FullConfig());
        var (_, _, payload) = MakeService().Deserialize(json);
        Assert.Equal(AnnouncementPriority.High, payload!.Priority);
    }

    [Fact]
    public void RoundTrip_PreservesAiSessionKeys()
    {
        var json = MakeService().Serialize(FullConfig());
        var (_, _, payload) = MakeService().Deserialize(json);
        Assert.Equal(["lastSystem", "jumpCount"], payload!.AiSessionKeys);
    }

    [Fact]
    public void RoundTrip_PreservesBooleanFlags()
    {
        var json = MakeService().Serialize(FullConfig());
        var (_, _, payload) = MakeService().Deserialize(json);
        Assert.True(payload!.AiIncludeStatus);
        Assert.True(payload.AiIncludeNavRoute);
        Assert.True(payload.DisplayTitle);
        Assert.True(payload.AnnounceTitle);
        Assert.True(payload.ShowOverlayNotification);
    }

    [Fact]
    public void RoundTrip_PreservesTtsProsody()
    {
        var json = MakeService().Serialize(FullConfig());
        var (_, _, payload) = MakeService().Deserialize(json);
        Assert.Equal(10, payload!.TtsRateBase);
        Assert.Equal(5,  payload.TtsRateVariability);
        Assert.Equal(-3, payload.TtsPitchBase);
        Assert.Equal(2,  payload.TtsPitchVariability);
    }

    [Fact]
    public void RoundTrip_PreservesPipelineId()
    {
        var original = FullConfig();
        var json = MakeService().Serialize(original);
        var (_, _, payload) = MakeService().Deserialize(json);
        Assert.Equal(original.PipelineId, payload!.PipelineId);
    }

    [Fact]
    public void RoundTrip_PreservesLastModified()
    {
        var original = FullConfig();
        var json = MakeService().Serialize(original);
        var (_, _, payload) = MakeService().Deserialize(json);
        Assert.Equal(original.LastModified, payload!.LastModified);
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
    public void Deserialize_WhitespaceString_ReturnsError()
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
        var json = """{"edaiExportVersion":"","configuration":{"title":"Test","triggerEvent":"FSDJump"}}""";
        var (valid, error, payload) = MakeService().Deserialize(json);
        Assert.False(valid);
        Assert.NotNull(error);
        Assert.Null(payload);
    }

    [Fact]
    public void Deserialize_MissingConfigurationBlock_ReturnsError()
    {
        var json = """{"edaiExportVersion":"2.0"}""";
        var (valid, error, payload) = MakeService().Deserialize(json);
        Assert.False(valid);
        Assert.NotNull(error);
        Assert.Null(payload);
    }

    [Fact]
    public void Deserialize_MissingTitle_ReturnsError()
    {
        var json = """{"edaiExportVersion":"2.0","configuration":{"triggerEvent":"FSDJump"}}""";
        var (valid, error, payload) = MakeService().Deserialize(json);
        Assert.False(valid);
        Assert.NotNull(error);
        Assert.Null(payload);
    }

    [Fact]
    public void Deserialize_EmptyTitle_ReturnsError()
    {
        var json = """{"edaiExportVersion":"2.0","configuration":{"title":"","triggerEvent":"FSDJump"}}""";
        var (valid, error, payload) = MakeService().Deserialize(json);
        Assert.False(valid);
        Assert.NotNull(error);
        Assert.Null(payload);
    }

    [Fact]
    public void Deserialize_ScriptProcessingType_Preserves()
    {
        var config = new EventConfigurationModel
        {
            Title          = "Script Config",
            TriggerEvent   = "Docked",
            ProcessingType = ScriptProcessingType.Script,
            ProcessScript  = "Result.Announcement = \"Docked!\";",
        };
        var json = MakeService().Serialize(config);
        var (valid, _, payload) = MakeService().Deserialize(json);
        Assert.True(valid);
        Assert.Equal(ScriptProcessingType.Script, payload!.ProcessingType);
        Assert.Equal("Result.Announcement = \"Docked!\";", payload.ProcessScript);
    }

    [Fact]
    public void Deserialize_NullModelOverride_NotIncludedInJson()
    {
        var config = new EventConfigurationModel { Title = "T", TriggerEvent = "E" };
        var json = MakeService().Serialize(config);
        Assert.DoesNotContain("modelOverride", json, StringComparison.OrdinalIgnoreCase);
    }
}
