using LearnLuxembourgish.Shared.Models;

namespace LearnLuxembourgish.Shared.Services;

public sealed class PronunciationComparisonInputNormalizationService
{
    public NormalizedPronunciationComparisonInput Normalize(
        PronunciationComparisonRequest request,
        string clientContext = "Shared")
    {
        ArgumentNullException.ThrowIfNull(request);

        var promptId = string.IsNullOrWhiteSpace(request.PromptId)
            ? string.Empty
            : request.PromptId.Trim();

        var promptText = string.IsNullOrWhiteSpace(request.PromptText)
            ? string.Empty
            : request.PromptText.Trim();

        var normalizedContext = string.IsNullOrWhiteSpace(clientContext)
            ? "Shared"
            : clientContext.Trim();

        return new NormalizedPronunciationComparisonInput(
            promptId,
            promptText,
            NormalizeAudio(request.ReferenceAudio),
            NormalizeAudio(request.LearnerAudio),
            normalizedContext);
    }

    private static Stream? NormalizeAudio(Stream? audio)
    {
        if (audio is null)
        {
            return null;
        }

        if (!audio.CanSeek)
        {
            return audio;
        }

        var originalPosition = audio.Position;
        audio.Position = 0;
        return audio;
    }
}

public sealed record NormalizedPronunciationComparisonInput(
    string PromptId,
    string PromptText,
    Stream? ReferenceAudio,
    Stream? LearnerAudio,
    string ClientContext);
