using LearnLuxembourgish.Shared.Services;

namespace LearnLuxembourgish.Shared.Models;

public sealed class PronunciationComparisonOptions
{
    public const string SectionName = "PronunciationComparison";

    public string ReferenceAudioSource { get; set; } = "DSproochmaschinn";

    public int ReferenceCacheVersion { get; set; } = 2;

    public double MinRecordingDurationSeconds { get; set; } = 0.75;

    public double MaxRecordingDurationSeconds { get; set; } = 12.0;

    public int MaxRecordingBytes { get; set; } = 2 * 1024 * 1024;

    public int MaxAttemptHistoryCount { get; set; } = 5;

    public long MaxAttemptHistoryBytes { get; set; } = 4 * 1024 * 1024;

    public double DtwTimingVariationPercent { get; set; } = 25.0;

    public bool DisableDetailedWaveformComparison { get; set; } = true;
}

public enum ReferenceAudioSourceType
{
    DSproochmaschinn = 0,
    LocalCache = 1
}

public enum PronunciationScoreBand
{
    Strong = 4,
    Medium = 3,
    Low = 2,
    VeryLow = 1
}

public enum PronunciationValidityState
{
    Valid = 0,
    Invalid = 1,
    Cancelled = 2
}

public enum PronunciationFeedbackBand
{
    Strong = 4,
    Good = 3,
    Developing = 2,
    Unusable = 1
}

public sealed record PronunciationSemanticClassification(
    PronunciationValidityState ValidityState,
    PronunciationFeedbackBand FeedbackBand,
    bool ShouldRenderScore,
    string SemanticLabel,
    string GuidanceMessage);

public static class PronunciationFeedbackCatalog
{
    public static string GetFeedbackText(PronunciationScoreBand band) => band switch
    {
        PronunciationScoreBand.Strong => "This is a strong overall match. Keep the pacing, rhythm, and clarity steady for repeatable results.",
        PronunciationScoreBand.Medium => "This is a close attempt. Try a slightly clearer and more even delivery with a steady pace.",
        PronunciationScoreBand.Low => "This attempt is developing. Try a calmer and clearer take with more even pacing.",
        _ => "This attempt needs a clearer take. Please record again with a steady pace and a natural speaking voice."
    };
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
    string? ErrorCode = null,
    PronunciationScoreBand ScoreBand = PronunciationScoreBand.VeryLow,
    bool IsCancelled = false,
    string? GuidanceMessage = null)
{
    private PronunciationSemanticClassification SemanticClassification =>
        new PronunciationSemanticPolicyService().Classify(OverallScore, IsValid, ScoreBand, ErrorCode, IsCancelled);

    public PronunciationValidityState ValidityState => SemanticClassification.ValidityState;
    public PronunciationFeedbackBand FeedbackBand => SemanticClassification.FeedbackBand;
    public bool ShouldRenderScore => SemanticClassification.ShouldRenderScore;
    public string SemanticLabel => SemanticClassification.SemanticLabel;

    public string ScoreLabel => FeedbackBand switch
    {
        PronunciationFeedbackBand.Strong => "Strong",
        PronunciationFeedbackBand.Good => "Good",
        PronunciationFeedbackBand.Developing => "Needs work",
        _ => "Retry"
    };
}

public sealed record PronunciationAttemptHistoryEntry(
    string AttemptId,
    string PromptId,
    string PromptText,
    int AttemptNumber,
    DateTimeOffset RecordedAtUtc,
    PronunciationComparisonOutcome Outcome,
    byte[]? ReferenceAudioData,
    byte[]? LearnerAudioData);

public sealed record PronunciationReplaySession(
    string PromptId,
    string ReferenceAudioDataUrl,
    string LearnerAudioDataUrl,
    int AttemptCount,
    bool CanReplayReference,
    bool CanReplayAttempt);

public sealed record PronunciationRecordingValidationResult(
    bool IsValid,
    string? ErrorCode,
    string GuidanceMessage);
