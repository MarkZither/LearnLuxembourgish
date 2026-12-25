using LearnLuxembourgish.Shared.Models;

namespace LearnLuxembourgish.Shared.Services;

public sealed class PronunciationSemanticPolicyService
{
    public PronunciationSemanticClassification Classify(
        double overallScore,
        bool isValid,
        PronunciationScoreBand scoreBand,
        string? errorCode = null,
        bool isCancelled = false)
    {
        if (isCancelled)
        {
            return new PronunciationSemanticClassification(
                PronunciationValidityState.Cancelled,
                PronunciationFeedbackBand.Unusable,
                false,
                "Cancelled",
                "Comparison was cancelled before a final result could be shown.");
        }

        if (!isValid || !string.IsNullOrWhiteSpace(errorCode) || overallScore < 0d)
        {
            return new PronunciationSemanticClassification(
                PronunciationValidityState.Invalid,
                PronunciationFeedbackBand.Unusable,
                false,
                "Retry",
                "This attempt is not scoreable yet. Please try a clearer recording.");
        }

        return scoreBand switch
        {
            PronunciationScoreBand.Strong => new PronunciationSemanticClassification(
                PronunciationValidityState.Valid,
                PronunciationFeedbackBand.Strong,
                true,
                "Strong",
                PronunciationFeedbackCatalog.GetFeedbackText(PronunciationScoreBand.Strong)),
            PronunciationScoreBand.Medium => new PronunciationSemanticClassification(
                PronunciationValidityState.Valid,
                PronunciationFeedbackBand.Good,
                true,
                "Good",
                PronunciationFeedbackCatalog.GetFeedbackText(PronunciationScoreBand.Medium)),
            PronunciationScoreBand.Low => new PronunciationSemanticClassification(
                PronunciationValidityState.Valid,
                PronunciationFeedbackBand.Developing,
                true,
                "Needs work",
                PronunciationFeedbackCatalog.GetFeedbackText(PronunciationScoreBand.Low)),
            _ => new PronunciationSemanticClassification(
                PronunciationValidityState.Valid,
                PronunciationFeedbackBand.Developing,
                true,
                "Needs work",
                PronunciationFeedbackCatalog.GetFeedbackText(PronunciationScoreBand.VeryLow))
        };
    }
}
