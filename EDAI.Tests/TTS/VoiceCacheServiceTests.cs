using EDAI.Core.TTS;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EDAI.Tests.TTS;

public sealed class VoiceCacheServiceHotCacheTests
{
    private static VoiceCacheService MakeService(IVoiceCacheRepository? repo = null)
    {
        repo ??= Mock.Of<IVoiceCacheRepository>();
        return new VoiceCacheService(repo, Path.GetTempPath(), NullLogger<VoiceCacheService>.Instance);
    }

    [Fact]
    public async Task GetCachedAudio_AfterStore_HitsHotCacheWithoutDiskRead()
    {
        var repoMock = new Mock<IVoiceCacheRepository>();
        repoMock.Setup(r => r.InsertAsync(It.IsAny<VoiceCacheModel>())).Returns(Task.CompletedTask);
        // GetByHashAsync should never be called for a hot-cache hit
        repoMock.Setup(r => r.GetByHashAsync(It.IsAny<string>())).ReturnsAsync((VoiceCacheModel?)null);

        var svc      = MakeService(repoMock.Object);
        var audio    = new byte[] { 1, 2, 3 };

        await svc.StoreCachedAudioAsync("hello", "en-US-AriaNeural", "en-US", 1.0, 1.0, audio);

        // Second call must not hit the repo at all — served from hot cache
        var result = await svc.GetCachedAudioAsync("hello", "en-US-AriaNeural", "en-US", 1.0, 1.0);

        Assert.Equal(audio, result);
        repoMock.Verify(r => r.GetByHashAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public void ComputeHash_IsCaseFoldedAndWhitespaceNormalised()
    {
        var h1 = VoiceCacheService.ComputeHash("Hello World",  "v", "en-US", 1.0, 1.0);
        var h2 = VoiceCacheService.ComputeHash("hello  world", "v", "en-US", 1.0, 1.0);
        Assert.Equal(h1, h2);
    }

    [Fact]
    public async Task ClearCache_FlushesHotCache()
    {
        var repoMock = new Mock<IVoiceCacheRepository>();
        repoMock.Setup(r => r.InsertAsync(It.IsAny<VoiceCacheModel>())).Returns(Task.CompletedTask);
        repoMock.Setup(r => r.ClearAllAsync()).ReturnsAsync(1);
        repoMock.Setup(r => r.GetByHashAsync(It.IsAny<string>())).ReturnsAsync((VoiceCacheModel?)null);

        var svc   = MakeService(repoMock.Object);
        var audio = new byte[] { 9, 8, 7 };

        await svc.StoreCachedAudioAsync("hi", "v", "en-US", 1.0, 1.0, audio);
        await svc.ClearCacheAsync();

        // After clear, hot cache must be empty — falls through to repo (returns null)
        var result = await svc.GetCachedAudioAsync("hi", "v", "en-US", 1.0, 1.0);
        Assert.Null(result);
    }
}
