using System.Diagnostics;
using LearnLuxembourgish.Shared.Models;
using LearnLuxembourgish.Shared.Services;
using Moq;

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

        var reference = GenerateSpeechLikeAudio(addPauseNoise: false);
        var learner = GenerateSpeechLikeAudio(addPauseNoise: false, invertEnvelope: true);

        var result = service.Score(reference, learner);

        Assert.True(result.OverallScore < 55d, $"Expected a lower similarity score, but got {result.OverallScore}.");
        Assert.True(result.IsValid);
        Assert.True(result.ScoreBand is PronunciationScoreBand.Low or PronunciationScoreBand.VeryLow);
    }

    [Fact]
    public void PronunciationRecordingValidationService_RejectsSilentRecording()
    {
        var service = new PronunciationRecordingValidationService();

        using var recording = new MemoryStream(WrapPcmAsWav(new byte[32000], 16000));
        var result = service.Validate(recording);

        Assert.False(result.IsValid);
        Assert.Equal("SilentRecording", result.ErrorCode);
        Assert.Contains("speech", result.GuidanceMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task PronunciationComparisonOrchestrator_RejectsShortRecordingBeforeScoring()
    {
        var orchestrator = new PronunciationComparisonOrchestrator(
            new ReferenceAudioCacheService(),
            new StubReferenceAudioSourceService(),
            new AudioPreprocessingService(),
            new LocalPronunciationScoringService(),
            new ReferenceAudioPreparationService(new ReferenceAudioCacheService(), new StubReferenceAudioSourceService()));

        using var learnerAudio = new MemoryStream(WrapPcmAsWav(new byte[2000], 16000));
        var outcome = await orchestrator.CompareAsync(new PronunciationComparisonRequest("prompt-1", "Hello", null, learnerAudio));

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

    [Fact]
    public async Task ReferenceAudioPreparationService_ForwardsPromptTextToSource()
    {
        var source = new RecordingReferenceAudioSourceService();
        var service = new ReferenceAudioPreparationService(new ReferenceAudioCacheService(), source);

        await service.PrepareAsync(
            new PronunciationComparisonRequest("prompt-local-comparison", "Moien", null, null));

        Assert.Equal("Moien", source.LastRequestedText);
    }

    [Fact]
    public async Task ReferenceAudioPreparationService_UsesDifferentReferences_WhenPromptTextChanges()
    {
        var source = new RecordingReferenceAudioSourceService();
        var service = new ReferenceAudioPreparationService(new ReferenceAudioCacheService(), source);

        var first = await service.PrepareAsync(
            new PronunciationComparisonRequest("prompt-local-comparison", "Moien", null, null));
        var second = await service.PrepareAsync(
            new PronunciationComparisonRequest("prompt-local-comparison", "Äddi", null, null));

        Assert.True(first.IsReady);
        Assert.True(second.IsReady);
        Assert.Equal(2, source.RequestCount);
        Assert.NotEqual(first.AudioData, second.AudioData);
    }

    [Fact]
    public async Task ReferenceAudioPreparationService_ReusesReference_WhenPromptTextIsUnchanged()
    {
        var source = new RecordingReferenceAudioSourceService();
        var service = new ReferenceAudioPreparationService(new ReferenceAudioCacheService(), source);

        var first = await service.PrepareAsync(
            new PronunciationComparisonRequest("prompt-local-comparison", "Moien", null, null));
        var second = await service.PrepareAsync(
            new PronunciationComparisonRequest("prompt-local-comparison", "  Moien  ", null, null));

        Assert.True(first.IsReady);
        Assert.True(second.IsReady);
        Assert.Equal(1, source.RequestCount);
        Assert.Equal(first.AudioData, second.AudioData);
    }

    [Fact]
    public async Task DSproochmaschinnReferenceAudioSourceService_GeneratesAudioFromPromptText()
    {
        var sproochmaschinn = new Mock<ISproochmaschinnService>();
        sproochmaschinn
            .Setup(service => service.GenerateAudioAsync("Moien", It.IsAny<CancellationToken>()))
            .ReturnsAsync(([1], "audio/wav"));
        var service = new DSproochmaschinnReferenceAudioSourceService(sproochmaschinn.Object);

        var result = await service.GetReferenceAudioAsync("prompt-local-comparison", "Moien");

        Assert.NotNull(result);
        sproochmaschinn.Verify(
            provider => provider.GenerateAudioAsync("Moien", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public void PronunciationRecordingValidationService_DoesNotCountWavHeaderAsAudioSamples()
    {
        var service = new PronunciationRecordingValidationService();
        var pcm = GenerateTonePcm(220d, 0.349d, 16000, 12000);
        var wav = WrapPcmAsWav(pcm, 16000);

        var result = service.Validate(wav);

        Assert.False(result.IsValid);
        Assert.Equal("TooShort", result.ErrorCode);
    }

    [Fact]
    public void LocalPronunciationScoringService_CompletesSeveralSecondRecordingPromptly()
    {
        var service = new LocalPronunciationScoringService();
        var reference = GenerateTone(220d, 4d, 16000, 12000);
        var learner = GenerateTone(215d, 4d, 16000, 13000);
        var stopwatch = Stopwatch.StartNew();

        var result = service.Score(reference, learner);

        stopwatch.Stop();
        Assert.True(
            stopwatch.Elapsed < TimeSpan.FromSeconds(5),
            $"Expected scoring to remain bounded, but it took {stopwatch.Elapsed}.");
        Assert.True(result.IsValid);
        Assert.InRange(result.OverallScore, 0d, 100d);
    }

    [Fact]
    public void LocalPronunciationScoringService_ObservesCancellation()
    {
        var service = new LocalPronunciationScoringService();
        var audio = GenerateTone(220d, 4d, 16000, 12000);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() => service.Score(audio, audio, cancellation.Token));
    }

    [Fact]
    public void LocalPronunciationScoringService_ReturnsScore_ForValidPcmAudioAfterOptimization()
    {
        var service = new LocalPronunciationScoringService();
        var reference = GenerateTone(240d, 1d, 16000, 12000);
        var learner = GenerateTone(235d, 1.05d, 16000, 11000);

        var result = service.Score(reference, learner);

        Assert.True(result.IsValid);
        Assert.InRange(result.OverallScore, 35d, 100d);
    }

    [Fact]
    public async Task PronunciationComparisonOrchestrator_ReturnsRenderedScore_ForNoisyProcessableRecording()
    {
        var referencePcm = GenerateSpeechLikePcm(addPauseNoise: false);
        var learnerPcm = GenerateSpeechLikePcm(addPauseNoise: true);
        var orchestrator = CreateOrchestrator();
        using var referenceAudio = new MemoryStream(WrapPcmAsWav(referencePcm, 16000));
        using var learnerAudio = new MemoryStream(WrapPcmAsWav(learnerPcm, 16000));

        var outcome = await orchestrator.CompareAsync(
            new PronunciationComparisonRequest("prompt-1", "Moien", referenceAudio, learnerAudio));

        Assert.True(outcome.IsValid);
        Assert.True(outcome.ShouldRenderScore);
        Assert.InRange(outcome.OverallScore, 0d, 100d);
        Assert.True(outcome.OverallScore > 0d, $"Expected a numeric advisory score, but got {outcome.OverallScore}.");
        Assert.Null(outcome.ErrorCode);
    }

    [Fact]
    public async Task PronunciationComparisonOrchestrator_ScoresPreparedAudioWithoutASecondPreprocessingPass()
    {
        var referencePcm = GenerateSpeechLikePcm(addPauseNoise: false);
        var learnerPcm = GenerateSpeechLikePcm(addPauseNoise: false);
        EmbedRiffLikePcmPrefix(referencePcm, referencePayloadIsSilent: true);
        EmbedRiffLikePcmPrefix(learnerPcm, referencePayloadIsSilent: false);
        var orchestrator = CreateOrchestrator();
        using var referenceAudio = new MemoryStream(WrapPcmAsWav(referencePcm, 16000));
        using var learnerAudio = new MemoryStream(WrapPcmAsWav(learnerPcm, 16000));

        var outcome = await orchestrator.CompareAsync(
            new PronunciationComparisonRequest("prompt-1", "Moien", referenceAudio, learnerAudio));

        Assert.True(outcome.IsValid);
        Assert.True(outcome.OverallScore > 50d, $"Expected the prepared full signals to be scored, but got {outcome.OverallScore}.");
        Assert.True(outcome.ShouldRenderScore);
    }

    [Fact]
    public void LocalPronunciationScoringService_KeepsEnvelopeScore_WhenZeroCrossingPatternsDiffer()
    {
        var service = new LocalPronunciationScoringService();
        var reference = GenerateSpeechLikeAudio(addPauseNoise: false);
        var learner = GenerateSpeechLikeAudio(addPauseNoise: false, invertEnvelope: true);

        var result = service.Score(reference, learner);

        Assert.True(result.OverallScore > 50d, $"Expected pause noise not to collapse the envelope score, but got {result.OverallScore}.");
        Assert.True(result.IsValid);
    }

    [Fact]
    public void PronunciationSemanticPolicyService_TreatsVeryLowNumericScoreAsDevelopingFeedback()
    {
        var service = new PronunciationSemanticPolicyService();

        var outcome = service.Classify(12d, true, PronunciationScoreBand.VeryLow);

        Assert.Equal(PronunciationValidityState.Valid, outcome.ValidityState);
        Assert.Equal(PronunciationFeedbackBand.Developing, outcome.FeedbackBand);
        Assert.True(outcome.ShouldRenderScore);
    }

    private static PronunciationComparisonOrchestrator CreateOrchestrator()
    {
        var cache = new ReferenceAudioCacheService();
        var source = new StubReferenceAudioSourceService();
        return new PronunciationComparisonOrchestrator(
            cache,
            source,
            new AudioPreprocessingService(),
            new LocalPronunciationScoringService(),
            new ReferenceAudioPreparationService(cache, source));
    }

    private static byte[] GenerateSpeechLikeAudio(bool addPauseNoise, bool invertEnvelope = false)
        => WrapPcmAsWav(GenerateSpeechLikePcm(addPauseNoise, invertEnvelope), 16000);

    private static byte[] GenerateSpeechLikePcm(bool addPauseNoise, bool invertEnvelope = false)
    {
        const int sampleRate = 16000;
        const double durationSeconds = 1.2d;
        var sampleCount = (int)(sampleRate * durationSeconds);
        var samples = new short[sampleCount];

        for (var index = 0; index < sampleCount; index++)
        {
            var time = index / (double)sampleRate;
            var isSpeech = time >= 0.05d && time < 0.32d
                || time >= 0.46d && time < 0.73d
                || time >= 0.86d && time < 1.14d;

            if (invertEnvelope)
            {
                isSpeech = !isSpeech;
            }

            var sample = isSpeech
                ? (short)(Math.Sin(2d * Math.PI * 210d * time) * 9000d
                    + Math.Sin(2d * Math.PI * 420d * time) * 2500d)
                : addPauseNoise
                    ? (short)(Math.Sin(2d * Math.PI * 6200d * time) * 90d)
                    : (short)0;

            samples[index] = sample;
        }

        var bytes = new byte[samples.Length * sizeof(short)];
        Buffer.BlockCopy(samples, 0, bytes, 0, bytes.Length);
        return bytes;
    }

    private static void EmbedRiffLikePcmPrefix(byte[] pcm, bool referencePayloadIsSilent)
    {
        System.Text.Encoding.ASCII.GetBytes("RIFF").CopyTo(pcm, 0);
        System.Text.Encoding.ASCII.GetBytes("????").CopyTo(pcm, 4);
        System.Text.Encoding.ASCII.GetBytes("WAVE").CopyTo(pcm, 8);
        System.Text.Encoding.ASCII.GetBytes("data").CopyTo(pcm, 12);
        BitConverter.GetBytes(32).CopyTo(pcm, 16);

        for (var index = 20; index < 52; index++)
        {
            pcm[index] = referencePayloadIsSilent
                ? (byte)0
                : (byte)(index % 2 == 0 ? 0xFF : 0x7F);
        }

        BitConverter.GetBytes((short)31000).CopyTo(pcm, pcm.Length - 2);
    }

    private sealed class RecordingReferenceAudioSourceService : IReferenceAudioSourceService
    {
        public int RequestCount { get; private set; }
        public string? LastRequestedText { get; private set; }

        public Task<(byte[] AudioData, string ContentType)?> GetReferenceAudioAsync(
            string referenceId,
            string referenceText,
            CancellationToken cancellationToken = default)
        {
            RequestCount++;
            LastRequestedText = referenceText;
            var audioData = GenerateTonePcm(200d + RequestCount * 20d, 1d, 16000, 10000);
            return Task.FromResult<(byte[] AudioData, string ContentType)?>((WrapPcmAsWav(audioData, 16000), "audio/wav"));
        }
    }

    private sealed class StubReferenceAudioSourceService : IReferenceAudioSourceService
    {
        public Task<(byte[] AudioData, string ContentType)?> GetReferenceAudioAsync(
            string referenceId,
            string referenceText,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<(byte[] AudioData, string ContentType)?>(null);
        }
    }

    private static byte[] GenerateTone(double frequency, double durationSeconds, int sampleRate, short amplitude)
        => WrapPcmAsWav(GenerateTonePcm(frequency, durationSeconds, sampleRate, amplitude), sampleRate);

    private static byte[] GenerateTonePcm(double frequency, double durationSeconds, int sampleRate, short amplitude)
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

    private static byte[] WrapPcmAsWav(byte[] pcmData, int sampleRate)
    {
        var buffer = new byte[44 + pcmData.Length];

        System.Text.Encoding.ASCII.GetBytes("RIFF").CopyTo(buffer, 0);
        BitConverter.GetBytes(36 + pcmData.Length).CopyTo(buffer, 4);
        System.Text.Encoding.ASCII.GetBytes("WAVE").CopyTo(buffer, 8);
        System.Text.Encoding.ASCII.GetBytes("fmt ").CopyTo(buffer, 12);
        BitConverter.GetBytes(16).CopyTo(buffer, 16);
        BitConverter.GetBytes((ushort)1).CopyTo(buffer, 20);
        BitConverter.GetBytes((ushort)1).CopyTo(buffer, 22);
        BitConverter.GetBytes(sampleRate).CopyTo(buffer, 24);
        BitConverter.GetBytes(sampleRate * 2).CopyTo(buffer, 28);
        BitConverter.GetBytes((ushort)2).CopyTo(buffer, 32);
        BitConverter.GetBytes((ushort)16).CopyTo(buffer, 34);
        System.Text.Encoding.ASCII.GetBytes("data").CopyTo(buffer, 36);
        BitConverter.GetBytes(pcmData.Length).CopyTo(buffer, 40);
        pcmData.CopyTo(buffer, 44);
        return buffer;
    }
}
