using LearnLuxembourgish.Shared.Models;
using LearnLuxembourgish.Shared.Services;

namespace LearnLuxembourgish.Tests;

public class PronunciationComparisonInputNormalizationServiceTests
{
    [Fact]
    public void Normalize_TrimsWhitespace_FromPromptIdAndPromptText()
    {
        var service = new PronunciationComparisonInputNormalizationService();
        var request = new PronunciationComparisonRequest("  prompt-1  ", "  Hello  ", null, null);

        var result = service.Normalize(request);

        Assert.Equal("prompt-1", result.PromptId);
        Assert.Equal("Hello", result.PromptText);
    }

    [Fact]
    public void Normalize_UsesEmptyString_ForWhiteSpacePromptId()
    {
        var service = new PronunciationComparisonInputNormalizationService();
        var request = new PronunciationComparisonRequest("   ", "Hello", null, null);

        var result = service.Normalize(request);

        Assert.Equal(string.Empty, result.PromptId);
    }

    [Fact]
    public void Normalize_DefaultsClientContextToShared_WhenContextIsWhiteSpace()
    {
        var service = new PronunciationComparisonInputNormalizationService();
        var request = new PronunciationComparisonRequest("prompt-1", "Hello", null, null);

        var result = service.Normalize(request, "   ");

        Assert.Equal("Shared", result.ClientContext);
    }

    [Fact]
    public void Normalize_UsesProvidedClientContext_WhenNotEmpty()
    {
        var service = new PronunciationComparisonInputNormalizationService();
        var request = new PronunciationComparisonRequest("prompt-1", "Hello", null, null);

        var result = service.Normalize(request, "Mobile");

        Assert.Equal("Mobile", result.ClientContext);
    }

    [Fact]
    public void Normalize_ReturnsNullAudio_ForNullStreams()
    {
        var service = new PronunciationComparisonInputNormalizationService();
        var request = new PronunciationComparisonRequest("prompt-1", "Hello", null, null);

        var result = service.Normalize(request);

        Assert.Null(result.ReferenceAudio);
        Assert.Null(result.LearnerAudio);
    }

    [Fact]
    public void Normalize_ResetsSeekableStreamPositionToZero()
    {
        var service = new PronunciationComparisonInputNormalizationService();
        using var audio = new MemoryStream(new byte[] { 1, 2, 3 });
        audio.Position = 2;
        var request = new PronunciationComparisonRequest("prompt-1", "Hello", null, audio);

        var result = service.Normalize(request);

        Assert.Equal(0, result.LearnerAudio!.Position);
    }

    [Fact]
    public void Normalize_ThrowsArgumentNullException_ForNullRequest()
    {
        var service = new PronunciationComparisonInputNormalizationService();
        Assert.Throws<ArgumentNullException>(() => service.Normalize(null!));
    }
}
