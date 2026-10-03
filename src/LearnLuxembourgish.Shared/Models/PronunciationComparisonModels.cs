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
