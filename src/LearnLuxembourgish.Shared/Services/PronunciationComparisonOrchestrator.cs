using LearnLuxembourgish.Shared.Models;

namespace LearnLuxembourgish.Shared.Services;

public sealed class PronunciationComparisonOrchestrator
{
    private readonly IReferenceAudioCacheService _referenceAudioCacheService;
    private readonly IReferenceAudioSourceService _referenceAudioSourceService;
    private readonly AudioPreprocessingService _audioPreprocessingService;
    private readonly LocalPronunciationScoringService _localPronunciationScoringService;
    private readonly ReferenceAudioPreparationService _referenceAudioPreparationService;
    private readonly PronunciationRecordingValidationService _pronunciationRecordingValidationService;

    public PronunciationComparisonOrchestrator(
        IReferenceAudioCacheService referenceAudioCacheService,
        IReferenceAudioSourceService referenceAudioSourceService,
        AudioPreprocessingService audioPreprocessingService,
        LocalPronunciationScoringService localPronunciationScoringService,
        ReferenceAudioPreparationService referenceAudioPreparationService)
        : this(
            referenceAudioCacheService,
            referenceAudioSourceService,
            audioPreprocessingService,
            localPronunciationScoringService,
            referenceAudioPreparationService,
            new PronunciationRecordingValidationService())
    {
    }

    public PronunciationComparisonOrchestrator(
        IReferenceAudioCacheService referenceAudioCacheService,
        IReferenceAudioSourceService referenceAudioSourceService,
        AudioPreprocessingService audioPreprocessingService,
        LocalPronunciationScoringService localPronunciationScoringService,
        ReferenceAudioPreparationService referenceAudioPreparationService,
        PronunciationRecordingValidationService pronunciationRecordingValidationService)
    {
        _referenceAudioCacheService = referenceAudioCacheService;
        _referenceAudioSourceService = referenceAudioSourceService;
        _audioPreprocessingService = audioPreprocessingService;
        _localPronunciationScoringService = localPronunciationScoringService;
        _referenceAudioPreparationService = referenceAudioPreparationService;
        _pronunciationRecordingValidationService = pronunciationRecordingValidationService ?? throw new ArgumentNullException(nameof(pronunciationRecordingValidationService));
    }

    public event EventHandler<ComparisonProgress>? ProgressChanged;

    public async Task<PronunciationComparisonOutcome> CompareAsync(
        PronunciationComparisonRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.PromptId))
        {
            return new PronunciationComparisonOutcome(
                request.PromptId,
                0,
                "The prompt is missing. Please choose a valid exercise.",
                false,
                "InvalidPrompt");
        }

        if (request.LearnerAudio is null)
        {
            return new PronunciationComparisonOutcome(
                request.PromptId,
                0,
                "No recording was captured. Please try again.",
                false,
                "MissingAudio",
                PronunciationScoreBand.VeryLow,
                false,
                "No recording was captured. Please try again.");
        }

        var validationResult = _pronunciationRecordingValidationService.Validate(request.LearnerAudio, cancellationToken);
        if (!validationResult.IsValid)
        {
            return new PronunciationComparisonOutcome(
                request.PromptId,
                0,
                validationResult.GuidanceMessage,
                false,
                validationResult.ErrorCode,
                PronunciationScoreBand.VeryLow,
                false,
                validationResult.GuidanceMessage);
        }

        cancellationToken.ThrowIfCancellationRequested();
        ProgressChanged?.Invoke(this, new ComparisonProgress("Preparing reference", 15d, "Loading the prompt reference audio."));

        var referenceBytes = await PrepareReferenceAudioAsync(request, cancellationToken);
        if (referenceBytes.Length == 0)
        {
            return new PronunciationComparisonOutcome(
                request.PromptId,
                0,
                "The reference audio is not available right now. Please try again.",
                false,
                "ReferenceUnavailable");
        }

        ProgressChanged?.Invoke(this, new ComparisonProgress("Preprocessing audio", 55d, "Normalizing the learner and reference signals."));

        using var referenceStream = new MemoryStream(referenceBytes);
        using var learnerStream = request.LearnerAudio;

        var referencePreprocessed = _audioPreprocessingService.Preprocess(referenceStream, cancellationToken);
        var learnerPreprocessed = _audioPreprocessingService.Preprocess(learnerStream, cancellationToken);

        var scoreResult = _localPronunciationScoringService.Score(referencePreprocessed.ProcessedAudio, learnerPreprocessed.ProcessedAudio);
        var valid = scoreResult.IsValid;

        ProgressChanged?.Invoke(this, new ComparisonProgress("Scoring attempt", 90d, valid ? "Your pronunciation is being assessed." : "The recording needs a retry."));

        return new PronunciationComparisonOutcome(
            request.PromptId,
            Math.Clamp(scoreResult.OverallScore, 0d, 100d),
            scoreResult.Feedback,
            valid,
            valid ? null : "InsufficientAudio",
            scoreResult.ScoreBand);
    }

    private async Task<byte[]> PrepareReferenceAudioAsync(
        PronunciationComparisonRequest request,
        CancellationToken cancellationToken)
    {
        if (request.ReferenceAudio is not null)
        {
            return await ReadBytesAsync(request.ReferenceAudio, cancellationToken);
        }

        var prepared = await _referenceAudioPreparationService.PrepareAsync(request, cancellationToken);
        return prepared.AudioData ?? Array.Empty<byte>();
    }

    private static async Task<byte[]> ReadBytesAsync(Stream stream, CancellationToken cancellationToken)
    {
        if (!stream.CanSeek)
        {
            using var memory = new MemoryStream();
            await stream.CopyToAsync(memory, cancellationToken);
            return memory.ToArray();
        }

        var originalPosition = stream.Position;
        stream.Position = 0;

        try
        {
            using var memory = new MemoryStream();
            await stream.CopyToAsync(memory, cancellationToken);
            return memory.ToArray();
        }
        finally
        {
            stream.Position = originalPosition;
        }
    }
}

public sealed record ComparisonProgress(string Status, double ProgressPercent, string Message);
