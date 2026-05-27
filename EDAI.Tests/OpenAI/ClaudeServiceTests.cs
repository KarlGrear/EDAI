namespace EDAI.Tests.OpenAI;

public sealed class ClaudeServiceTests
{
    private static (ClaudeService Service, Mock<IErrorService> ErrorSvc) Make(string? key)
    {
        var settings = new Mock<ISettingsRepository>();
        settings.Setup(s => s.GetAsync())
                .ReturnsAsync(new SettingsModel { ClaudeApiKey = key });

        var errorSvc = new Mock<IErrorService>();
        var svc      = new ClaudeService(settings.Object, errorSvc.Object, NullLogger<ClaudeService>.Instance);
        return (svc, errorSvc);
    }

    [Fact]
    public async Task SendAsync_NullApiKey_ReturnsEmptyString()
    {
        var (svc, _) = Make(null);
        var result = await svc.SendAsync("Hello");
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public async Task SendAsync_EmptyApiKey_ReturnsEmptyString()
    {
        var (svc, _) = Make(string.Empty);
        var result = await svc.SendAsync("Hello");
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public async Task SendAsync_WhitespaceApiKey_ReturnsEmptyString()
    {
        var (svc, _) = Make("   ");
        var result = await svc.SendAsync("Hello");
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public async Task SendAsync_MissingApiKey_FirstCall_ReportsCritical()
    {
        var (svc, errorSvc) = Make(null);
        await svc.SendAsync("Hello");
        errorSvc.Verify(e => e.ReportCritical(It.IsAny<string>(), It.IsAny<string>(), null), Times.Once);
    }

    [Fact]
    public async Task SendAsync_MissingApiKey_SecondCall_ReportsMinorNotCritical()
    {
        var (svc, errorSvc) = Make(null);
        await svc.SendAsync("Hello");   // first call → ReportCritical
        await svc.SendAsync("Hello");   // second call → ReportMinor only

        errorSvc.Verify(e => e.ReportCritical(It.IsAny<string>(), It.IsAny<string>(), null), Times.Once);
        errorSvc.Verify(e => e.ReportMinor(It.IsAny<string>(), It.IsAny<string>(), null), Times.AtLeastOnce);
    }
}
