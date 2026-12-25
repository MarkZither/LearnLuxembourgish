using LearnLuxembourgish.Shared.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace LearnLuxembourgish.Shared.Services;

public sealed class PronunciationComparisonOrchestrator
{
    private readonly IReferenceAudioCacheService _referenceAudioCacheService;
    private readonly IReferenceAudioSourceService _referenceAudioSourceService;
    private readonly AudioPreprocessingService _audioPreprocessingService;
    private readonly LocalPronunciationScoringService _localPronunciationScoringService;
    private readonly ReferenceAudioPreparationService _referenceAudioPreparationService;
    private readonly PronunciationRecordingValidationService _pronunciationRecordingValidationService;
    private readonly PronunciationSemanticPolicyService _pronunciationSemanticPolicyService;
    private readonly PronunciationComparisonInputNormalizationService _pronunciationComparisonInputNormalizationService;
    private readonly ILogger<PronunciationComparisonOrchestrator> _logger;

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
            new PronunciationRecordingValidationService(),
            new PronunciationSemanticPolicyService(),
            new PronunciationComparisonInputNormalizationService(),
            null)
    {
    }

    public PronunciationComparisonOrchestrator(
        IReferenceAudioCacheService referenceAudioCacheService,
        IReferenceAudioSourceService referenceAudioSourceService,
        AudioPreprocessingService audioPreprocessingService,
        LocalPronunciationScoringService localPronunciationScoringService,
        ReferenceAudioPreparationService referenceAudioPreparationService,
        PronunciationRecordingValidationService pronunciationRecordingValidationService)
        : this(
            referenceAudioCacheService,
            referenceAudioSourceService,
            audioPreprocessingService,
            localPronunciationScoringService,
            referenceAudioPreparationService,
            pronunciationRecordingValidationService,
            new PronunciationSemanticPolicyService(),
            new PronunciationComparisonInputNormalizationService(),
            null)
    {
    }

    public PronunciationComparisonOrchestrator(
        IReferenceAudioCacheService referenceAudioCacheService,
        IReferenceAudioSourceService referenceAudioSourceService,
        AudioPreprocessingService audioPreprocessingService,
        LocalPronunciationScoringService localPronunciationScoringService,
        ReferenceAudioPreparationService referenceAudioPreparationService,
        PronunciationRecordingValidationService pronunciationRecordingValidationService,
        PronunciationSemanticPolicyService pronunciationSemanticPolicyService,
        PronunciationComparisonInputNormalizationService pronunciationComparisonInputNormalizationService,
        ILogger<PronunciationComparisonOrchestrator>? logger = null)
    {
        _referenceAudioCacheService = referenceAudioCacheService;
        _referenceAudioSourceService = referenceAudioSourceService;
        _audioPreprocessingService = audioPreprocessingService;
        _localPronunciationScoringService = localPronunciationScoringService;
        _referenceAudioPreparationService = referenceAudioPreparationService;
        _pronunciationRecordingValidationService = pronunciationRecordingValidationService ?? throw new ArgumentNullException(nameof(pronunciationRecordingValidationService));
        _pronunciationSemanticPolicyService = pronunciationSemanticPolicyService ?? throw new ArgumentNullException(nameof(pronunciationSemanticPolicyService));
        _pronunciationComparisonInputNormalizationService = pronunciationComparisonInputNormalizationService ?? throw new ArgumentNullException(nameof(pronunciationComparisonInputNormalizationService));
        _logger = logger ?? NullLogger<PronunciationComparisonOrchestrator>.Instance;
    }

    public event EventHandler<ComparisonProgress>? ProgressChanged;

    public async Task<PronunciationComparisonOutcome> CompareAsync(
        PronunciationComparisonRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedRequest = _pronunciationComparisonInputNormalizationService.Normalize(request, "Shared");

        if (string.IsNullOrWhiteSpace(normalizedRequest.PromptId))
        {
            var semantic = _pronunciationSemanticPolicyService.Classify(0d, false, PronunciationScoreBand.VeryLow, "InvalidPrompt");
            _logger.LogWarning("Pronunciation comparison rejected because the prompt id was missing.");
            return new PronunciationComparisonOutcome(
                normalizedRequest.PromptId,
                0,
                "The prompt is missing. Please choose a valid exercise.",
                false,
                "InvalidPrompt",
                PronunciationScoreBand.VeryLow,
                false,
                semantic.GuidanceMessage);
        }

        if (normalizedRequest.LearnerAudio is null)
        {
            var semantic = _pronunciationSemanticPolicyService.Classify(0d, false, PronunciationScoreBand.VeryLow, "MissingAudio");
            _logger.LogWarning("Pronunciation comparison for prompt {PromptId} has no learner audio. The recording did not start or was interrupted.", normalizedRequest.PromptId);
            return new PronunciationComparisonOutcome(
                normalizedRequest.PromptId,
                0,
                "No recording was captured. Please try again.",
                false,
                "MissingAudio",
                PronunciationScoreBand.VeryLow,
                false,
                semantic.GuidanceMessage);
        }

        AudioCanonicalizationResult learnerCanonical;
        try
        {
            learnerCanonical = _audioPreprocessingService.Canonicalize(normalizedRequest.LearnerAudio, cancellationToken);
        }
        catch (PronunciationAudioFormatException ex)
        {
            _logger.LogWarning("Pronunciation attempt for prompt {PromptId} used an invalid audio format. Error: {ErrorCode}", normalizedRequest.PromptId, "InvalidAudio");
            var semantic = _pronunciationSemanticPolicyService.Classify(0d, false, PronunciationScoreBand.VeryLow, "InvalidAudio");
            return new PronunciationComparisonOutcome(
                normalizedRequest.PromptId,
                0,
                ex.Message,
                false,
                "InvalidAudio",
                PronunciationScoreBand.VeryLow,
                false,
                semantic.GuidanceMessage);
        }

        var validationResult = _pronunciationRecordingValidationService.ValidateCanonical(learnerCanonical, cancellationToken);
        if (!validationResult.IsValid)
        {
            if (IsPermissionFailure(validationResult.ErrorCode))
            {
                _logger.LogWarning(
                    "Microphone permission or capture setup failed for prompt {PromptId}. Error code: {ErrorCode}. Guidance: {GuidanceMessage}",
                    normalizedRequest.PromptId,
                    validationResult.ErrorCode,
                    validationResult.GuidanceMessage);
            }
            else
            {
                _logger.LogWarning(
                    "Pronunciation attempt validation failed for prompt {PromptId}. Error code: {ErrorCode}. Guidance: {GuidanceMessage}",
                    normalizedRequest.PromptId,
                    validationResult.ErrorCode,
                    validationResult.GuidanceMessage);
            }

            var semantic = _pronunciationSemanticPolicyService.Classify(0d, false, PronunciationScoreBand.VeryLow, validationResult.ErrorCode);
            return new PronunciationComparisonOutcome(
                normalizedRequest.PromptId,
                0,
                validationResult.GuidanceMessage,
                false,
                validationResult.ErrorCode,
                PronunciationScoreBand.VeryLow,
                false,
                semantic.GuidanceMessage);
        }

        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            ProgressChanged?.Invoke(this, new ComparisonProgress("Preparing reference", 15d, "Loading the prompt reference audio."));

            var normalizedRequestForReference = new PronunciationComparisonRequest(
                normalizedRequest.PromptId,
                normalizedRequest.PromptText,
                normalizedRequest.ReferenceAudio,
                null);

            var preparedReference = await _referenceAudioPreparationService.PrepareAsync(
                normalizedRequestForReference,
                cancellationToken);
            if (!preparedReference.IsReady || preparedReference.AudioData is not { Length: > 0 })
            {
                var errorCode = preparedReference.ErrorCode ?? "ReferenceUnavailable";
                _logger.LogWarning("Reference audio preparation failed for prompt {PromptId}. Error code: {ErrorCode}.", normalizedRequest.PromptId, errorCode);
                var semantic = _pronunciationSemanticPolicyService.Classify(0d, false, PronunciationScoreBand.VeryLow, errorCode);
                return new PronunciationComparisonOutcome(
                    normalizedRequest.PromptId,
                    0,
                    preparedReference.Message,
                    false,
                    errorCode,
                    PronunciationScoreBand.VeryLow,
                    false,
                    semantic.GuidanceMessage);
            }

            ProgressChanged?.Invoke(this, new ComparisonProgress("Preprocessing audio", 55d, "Normalizing the learner and reference signals."));

            var referenceCanonical = _audioPreprocessingService.Canonicalize(preparedReference.AudioData, cancellationToken);
            var referencePreprocessed = _audioPreprocessingService.PreprocessCanonical(referenceCanonical, cancellationToken);
            var learnerPreprocessed = _audioPreprocessingService.PreprocessCanonical(learnerCanonical, cancellationToken);

            var scoreResult = _localPronunciationScoringService.ScorePrepared(
                referencePreprocessed.ProcessedAudio,
                learnerPreprocessed.ProcessedAudio,
                cancellationToken);
            var valid = scoreResult.IsValid;
            var semanticOutcome = _pronunciationSemanticPolicyService.Classify(
                scoreResult.OverallScore,
                scoreResult.IsValid,
                scoreResult.ScoreBand,
                valid ? null : "InsufficientAudio");

            ProgressChanged?.Invoke(this, new ComparisonProgress("Scoring attempt", 90d, semanticOutcome.ValidityState == PronunciationValidityState.Valid ? "Your pronunciation is being assessed." : "The recording needs a retry."));

            return new PronunciationComparisonOutcome(
                normalizedRequest.PromptId,
                Math.Clamp(scoreResult.OverallScore, 0d, 100d),
                scoreResult.Feedback,
                valid,
                valid ? null : "InsufficientAudio",
                scoreResult.ScoreBand,
                false,
                semanticOutcome.GuidanceMessage);
        }
        catch (OperationCanceledException ex)
        {
            _logger.LogInformation(ex, "Pronunciation comparison was cancelled for prompt {PromptId}.", normalizedRequest.PromptId);
            return new PronunciationComparisonOutcome(
                normalizedRequest.PromptId,
                0,
                "Comparison was cancelled before a final result could be shown.",
                false,
                "Cancelled",
                PronunciationScoreBand.VeryLow,
                true,
                "Comparison was cancelled before a final result could be shown.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Pronunciation comparison failed on the active device for prompt {PromptId}. The learner should be prompted to retry.", normalizedRequest.PromptId);
            return new PronunciationComparisonOutcome(
                normalizedRequest.PromptId,
                0,
                "The device could not finish comparison. Please try again with a clearer recording.",
                false,
                "DeviceResourceFailure",
                PronunciationScoreBand.VeryLow,
                false,
                "The device could not finish comparison. Please try again with a clearer recording.");
        }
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

    private static bool IsPermissionFailure(string? errorCode)
        => string.Equals(errorCode, "PermissionDenied", StringComparison.OrdinalIgnoreCase)
            || string.Equals(errorCode, "MicrophoneUnavailable", StringComparison.OrdinalIgnoreCase)
            || string.Equals(errorCode, "MissingAudio", StringComparison.OrdinalIgnoreCase);
}

public sealed record ComparisonProgress(string Status, double ProgressPercent, string Message);
