using LearnLuxembourgish.Shared.Models;

namespace LearnLuxembourgish.Shared.Services;

public interface IPronunciationComparisonService
{
    Task<PronunciationComparisonOutcome> CompareAsync(
        PronunciationComparisonRequest request,
        CancellationToken cancellationToken = default);
}

public sealed record PronunciationComparisonRequest(
    string PromptId,
    string PromptText,
    Stream? ReferenceAudio,
    Stream? LearnerAudio);

public sealed record PronunciationComparisonOutcome(
    string PromptId,
    double OverallScore,
    string Feedback,
    bool IsValid,
    string? ErrorCode = null);
