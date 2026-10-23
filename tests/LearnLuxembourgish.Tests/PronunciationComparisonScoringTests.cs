using LearnLuxembourgish.Shared.Models;
using LearnLuxembourgish.Shared.Services;

namespace LearnLuxembourgish.Tests;

public class PronunciationComparisonScoringTests
{
    [Fact]
    public void LocalPronunciationScoringService_ReturnsStrongScore_ForSimilarWaveforms()
    {
        var service = new LocalPronunciationScoringService();

        var reference = GenerateTone(220d, 0.9d, 16000, 12000);
        var learner = GenerateTone(210d, 0.95d, 16000, 13000);

        var result = service.Score(reference, learner);

        Assert.True(result.OverallScore >= 70d, $"Expected a high similarity score, but got {result.OverallScore}.");
        Assert.True(result.IsValid);
        Assert.True(result.ScoreBand is PronunciationScoreBand.Strong or PronunciationScoreBand.Medium);
    }

    [Fact]
    public void LocalPronunciationScoringService_ReturnsLowScore_ForDifferentWaveforms()
    {
        var service = new LocalPronunciationScoringService();

        var reference = GenerateTone(220d, 0.9d, 16000, 12000);
        var learner = GenerateTone(440d, 0.9d, 16000, 1500);

        var result = service.Score(reference, learner);

        Assert.True(result.OverallScore < 55d, $"Expected a lower similarity score, but got {result.OverallScore}.");
        Assert.False(result.IsValid);
        Assert.True(result.ScoreBand is PronunciationScoreBand.Low or PronunciationScoreBand.VeryLow);
    }

    [Fact]
    public void PronunciationRecordingValidationService_RejectsSilentRecording()
    {
        var service = new PronunciationRecordingValidationService();

        using var recording = new MemoryStream(new byte[16000]);
        var result = service.Validate(recording);

        Assert.False(result.IsValid);
        Assert.Equal("SilentRecording", result.ErrorCode);
        Assert.Contains("speech", result.GuidanceMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void PronunciationComparisonOrchestrator_RejectsShortRecordingBeforeScoring()
    {
        var orchestrator = new PronunciationComparisonOrchestrator(
            new ReferenceAudioCacheService(),
            new StubReferenceAudioSourceService(),
            new AudioPreprocessingService(),
            new LocalPronunciationScoringService(),
            new ReferenceAudioPreparationService(new ReferenceAudioCacheService(), new StubReferenceAudioSourceService()));

        using var learnerAudio = new MemoryStream(new byte[2000]);
        var outcome = orchestrator.CompareAsync(new PronunciationComparisonRequest("prompt-1", "Hello", null, learnerAudio)).GetAwaiter().GetResult();

        Assert.False(outcome.IsValid);
        Assert.Equal("TooShort", outcome.ErrorCode);
        Assert.Contains("short", outcome.Feedback, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void PronunciationSemanticPolicyService_UsesConsistentCrossClientSemantics()
    {
        var service = new PronunciationSemanticPolicyService();

        var validOutcome = service.Classify(86d, true, PronunciationScoreBand.Strong);
        var invalidOutcome = service.Classify(20d, false, PronunciationScoreBand.VeryLow);

        Assert.Equal(PronunciationValidityState.Valid, validOutcome.ValidityState);
        Assert.Equal(PronunciationFeedbackBand.Strong, validOutcome.FeedbackBand);
        Assert.True(validOutcome.ShouldRenderScore);

        Assert.Equal(PronunciationValidityState.Invalid, invalidOutcome.ValidityState);
        Assert.Equal(PronunciationFeedbackBand.Unusable, invalidOutcome.FeedbackBand);
        Assert.False(invalidOutcome.ShouldRenderScore);
    }

    [Fact]
    public void PronunciationAttemptHistoryService_KeepsIndependentRetryOutcomes()
    {
        var service = new PronunciationAttemptHistoryService();

        var first = service.RecordAttempt(
            "prompt-1",
            "Moien",
            new PronunciationComparisonOutcome("prompt-1", 82d, "Strong", true, null, PronunciationScoreBand.Strong));

        var second = service.RecordAttempt(
            "prompt-1",
            "Moien",
            new PronunciationComparisonOutcome("prompt-1", 0d, "Retry", false, "TooShort", PronunciationScoreBand.VeryLow));

        Assert.Equal(2, service.Attempts.Count);
        Assert.True(service.Attempts[0].Outcome.IsValid);
        Assert.False(service.Attempts[1].Outcome.IsValid);
        Assert.Equal(first.AttemptId, service.Attempts[0].AttemptId);
        Assert.Equal(second.AttemptId, service.Attempts[1].AttemptId);
        Assert.Equal(2, service.GetLatestAttempt("prompt-1")?.AttemptNumber);
    }

    [Fact]
    public void PronunciationReplayService_BuildsPlaybackMetadataForReferenceAndAttempt()
    {
        var service = new PronunciationReplayService();
        var reference = GenerateTone(220d, 0.6d, 16000, 12000);
        var learner = GenerateTone(210d, 0.7d, 16000, 9000);

        var replaySession = service.CreateReplaySession("prompt-1", reference, learner, 2);

        Assert.True(replaySession.CanReplayReference);
        Assert.True(replaySession.CanReplayAttempt);
        Assert.Equal(2, replaySession.AttemptCount);
        Assert.Contains("data:audio/wav;base64,", replaySession.ReferenceAudioDataUrl, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("data:audio/wav;base64,", replaySession.LearnerAudioDataUrl, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class StubReferenceAudioSourceService : IReferenceAudioSourceService
    {
        public Task<(byte[] AudioData, string ContentType)?> GetReferenceAudioAsync(
            string referenceId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<(byte[] AudioData, string ContentType)?>(null);
        }
    }

    private static byte[] GenerateTone(double frequency, double durationSeconds, int sampleRate, short amplitude)
    {
        var sampleCount = (int)Math.Round(sampleRate * durationSeconds);
        var samples = new short[sampleCount];

        for (var index = 0; index < sampleCount; index++)
        {
            var time = index / (double)sampleRate;
            var phase = 2d * Math.PI * frequency * time;
            var sample = (short)(Math.Sin(phase) * amplitude);
            samples[index] = sample;
        }

        var bytes = new byte[samples.Length * sizeof(short)];
        Buffer.BlockCopy(samples, 0, bytes, 0, bytes.Length);
        return bytes;
    }
}
