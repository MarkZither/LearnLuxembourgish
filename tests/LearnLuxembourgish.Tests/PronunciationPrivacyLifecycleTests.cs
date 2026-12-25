extern alias LearnLuxembourgishWeb;

using LearnLuxembourgish.Shared.Models;
using LearnLuxembourgish.Shared.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LearnLuxembourgish.Tests;

public sealed class PronunciationPrivacyLifecycleTests
{
    [Fact]
    public void AttemptHistory_EnforcesCountAndByteBounds()
    {
        var history = CreateHistory(maxAttempts: 2, maxBytes: 20);
        for (var attempt = 1; attempt <= 4; attempt++)
        {
            history.RecordAttempt(
                "prompt",
                "Moien",
                CreateOutcome(),
                new byte[4],
                Enumerable.Repeat((byte)attempt, 6).ToArray());
        }

        Assert.Equal(2, history.Attempts.Count);
        Assert.Equal(3, history.Attempts[0].AttemptNumber);
        Assert.Equal(4, history.Attempts[1].AttemptNumber);
        Assert.Equal(4, history.Attempts[1].LearnerAudioData![0]);
    }

    [Fact]
    public void AttemptHistory_DropsOversizedAudioAndCopiesRetainedInput()
    {
        var history = CreateHistory(maxAttempts: 5, maxBytes: 16);
        var learner = Enumerable.Repeat((byte)7, 10).ToArray();
        var oversized = history.RecordAttempt("oversized", "Moien", CreateOutcome(), learner, learner);
        var retained = history.RecordAttempt("retained", "Moien", CreateOutcome(), learnerAudioData: learner);
        learner[0] = 99;

        Assert.Null(oversized.LearnerAudioData);
        Assert.NotNull(retained.LearnerAudioData);
        Assert.Equal(7, retained.LearnerAudioData[0]);
        Assert.DoesNotContain(history.GetAttempts("oversized"), entry => entry.LearnerAudioData is not null);
    }

    [Fact]
    public void AttemptHistory_DisposalZerosAndClearsLearnerAudio()
    {
        var history = CreateHistory(maxAttempts: 5, maxBytes: 100);
        var entry = history.RecordAttempt(
            "prompt",
            "Moien",
            CreateOutcome(),
            learnerAudioData: [1, 2, 3, 4]);

        history.Dispose();

        Assert.Empty(history.Attempts);
        Assert.All(entry.LearnerAudioData!, value => Assert.Equal(0, value));
    }

    [Fact]
    public async Task WebRegistration_IsolatesMutablePronunciationStatePerCircuitScope()
    {
        await using var factory = new WebApplicationFactory<LearnLuxembourgishWeb::Program>();
        await using var firstScope = factory.Services.CreateAsyncScope();
        await using var secondScope = factory.Services.CreateAsyncScope();

        var firstHistory = firstScope.ServiceProvider.GetRequiredService<PronunciationAttemptHistoryService>();
        var secondHistory = secondScope.ServiceProvider.GetRequiredService<PronunciationAttemptHistoryService>();
        var firstOrchestrator = firstScope.ServiceProvider.GetRequiredService<PronunciationComparisonOrchestrator>();
        var secondOrchestrator = secondScope.ServiceProvider.GetRequiredService<PronunciationComparisonOrchestrator>();
        var firstComparison = firstScope.ServiceProvider.GetRequiredService<IPronunciationComparisonService>();
        var secondComparison = secondScope.ServiceProvider.GetRequiredService<IPronunciationComparisonService>();
        var firstReplay = firstScope.ServiceProvider.GetRequiredService<PronunciationReplayService>();
        var secondReplay = secondScope.ServiceProvider.GetRequiredService<PronunciationReplayService>();
        var firstCapture = firstScope.ServiceProvider.GetRequiredService<IRecordingCaptureService>();
        var secondCapture = secondScope.ServiceProvider.GetRequiredService<IRecordingCaptureService>();
        var firstCache = firstScope.ServiceProvider.GetRequiredService<IReferenceAudioCacheService>();
        var secondCache = secondScope.ServiceProvider.GetRequiredService<IReferenceAudioCacheService>();

        Assert.NotSame(firstHistory, secondHistory);
        Assert.NotSame(firstOrchestrator, secondOrchestrator);
        Assert.NotSame(firstComparison, secondComparison);
        Assert.NotSame(firstReplay, secondReplay);
        Assert.NotSame(firstCapture, secondCapture);
        Assert.Same(firstScope.ServiceProvider.GetRequiredService<IMicrophonePermissionService>(), firstCapture);
        Assert.Same(firstCache, secondCache);
    }

    private static PronunciationAttemptHistoryService CreateHistory(int maxAttempts, long maxBytes)
        => new(Options.Create(new PronunciationComparisonOptions
        {
            MaxAttemptHistoryCount = maxAttempts,
            MaxAttemptHistoryBytes = maxBytes
        }));

    private static PronunciationComparisonOutcome CreateOutcome()
        => new("prompt", 80d, "Valid", true, null, PronunciationScoreBand.Strong);
}
