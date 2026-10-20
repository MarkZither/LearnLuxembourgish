namespace LearnLuxembourgish.Shared.Models;

public sealed class PronunciationComparisonOptions
{
    public const string SectionName = "PronunciationComparison";

    public string ReferenceAudioSource { get; set; } = "DSproochmaschinn";

    public int ReferenceCacheVersion { get; set; } = 1;

    public double MinRecordingDurationSeconds { get; set; } = 0.75;

    public double MaxRecordingDurationSeconds { get; set; } = 12.0;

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

public static class PronunciationFeedbackCatalog
{
    public static string GetFeedbackText(PronunciationScoreBand band) => band switch
    {
        PronunciationScoreBand.Strong => "Strong pronunciation pattern. Keep the rhythm and clarity consistent.",
        PronunciationScoreBand.Medium => "You are close. Try to match the timing and clarity of the reference more closely.",
        PronunciationScoreBand.Low => "The pronunciation is close but still a bit uneven. Try a cleaner and steadier attempt.",
        _ => "The recording was not strong enough to score. Please try a clearer attempt."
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
    public string ScoreLabel => ScoreBand switch
    {
        PronunciationScoreBand.Strong => "Strong",
        PronunciationScoreBand.Medium => "Good",
        PronunciationScoreBand.Low => "Needs work",
        _ => "Retry"
    };
}

public sealed record PronunciationRecordingValidationResult(
    bool IsValid,
    string? ErrorCode,
    string GuidanceMessage);
