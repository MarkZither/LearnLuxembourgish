using LearnLuxembourgish.Shared.Models;
using Microsoft.Extensions.Options;

namespace LearnLuxembourgish.Shared.Services;

public sealed class ReferenceAudioPreparationService
{
    private readonly IReferenceAudioCacheService _referenceAudioCacheService;
    private readonly IReferenceAudioSourceService _referenceAudioSourceService;
    private readonly AudioPreprocessingService _audioPreprocessingService;
    private readonly int _cacheVersion;

    public ReferenceAudioPreparationService(
        IReferenceAudioCacheService referenceAudioCacheService,
        IReferenceAudioSourceService referenceAudioSourceService)
        : this(
            referenceAudioCacheService,
            referenceAudioSourceService,
            new AudioPreprocessingService(),
            Options.Create(new PronunciationComparisonOptions()))
    {
    }

    public ReferenceAudioPreparationService(
        IReferenceAudioCacheService referenceAudioCacheService,
        IReferenceAudioSourceService referenceAudioSourceService,
        AudioPreprocessingService audioPreprocessingService,
        IOptions<PronunciationComparisonOptions> options)
    {
        _referenceAudioCacheService = referenceAudioCacheService;
        _referenceAudioSourceService = referenceAudioSourceService;
        _audioPreprocessingService = audioPreprocessingService;
        _cacheVersion = Math.Max(1, options.Value.ReferenceCacheVersion);
    }

    public async Task<ReferencePreparationResult> PrepareAsync(
        PronunciationComparisonRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.PromptId))
        {
            return ReferencePreparationResult.Failure("InvalidPrompt", "The prompt is missing. Please choose a valid exercise.");
        }

        if (string.IsNullOrWhiteSpace(request.PromptText))
        {
            return ReferencePreparationResult.Failure("InvalidPromptText", "The prompt text is missing. Please enter text to practice.");
        }

        var promptId = request.PromptId.Trim();
        var promptText = request.PromptText.Trim();

        if (request.ReferenceAudio is not null)
        {
            return Canonicalize(request.ReferenceAudio, cancellationToken);
        }

        var cacheKey = await _referenceAudioCacheService.GetCacheKeyAsync(
            promptId,
            promptText,
            "default",
            $"v{_cacheVersion}",
            cancellationToken);

        var cached = await _referenceAudioCacheService.GetAsync(cacheKey, cancellationToken);
        if (cached is { Length: > 0 })
        {
            return ReferencePreparationResult.Success(cached);
        }

        var reference = await _referenceAudioSourceService.GetReferenceAudioAsync(promptId, promptText, cancellationToken);
        if (reference is null)
        {
            return ReferencePreparationResult.Failure("ReferenceUnavailable", "The reference audio is not available right now. Please try again.");
        }

        if (!IsWavContentType(reference.Value.ContentType))
        {
            return ReferencePreparationResult.Failure(
                "UnsupportedReferenceAudio",
                $"The reference provider returned unsupported '{reference.Value.ContentType}' audio. Only PCM WAV is accepted.");
        }

        try
        {
            var canonical = _audioPreprocessingService.Canonicalize(reference.Value.AudioData, cancellationToken);
            var wav = canonical.ToWav();
            await _referenceAudioCacheService.SaveAsync(cacheKey, wav, cancellationToken);
            return ReferencePreparationResult.Success(wav);
        }
        catch (PronunciationAudioFormatException ex)
        {
            return ReferencePreparationResult.Failure("InvalidReferenceAudio", ex.Message);
        }
    }

    private ReferencePreparationResult Canonicalize(Stream stream, CancellationToken cancellationToken)
    {
        try
        {
            return ReferencePreparationResult.Success(
                _audioPreprocessingService.Canonicalize(stream, cancellationToken).ToWav());
        }
        catch (PronunciationAudioFormatException ex)
        {
            return ReferencePreparationResult.Failure("InvalidReferenceAudio", ex.Message);
        }
    }

    private static bool IsWavContentType(string contentType)
        => string.Equals(contentType, "audio/wav", StringComparison.OrdinalIgnoreCase)
            || string.Equals(contentType, "audio/wave", StringComparison.OrdinalIgnoreCase)
            || string.Equals(contentType, "audio/x-wav", StringComparison.OrdinalIgnoreCase);
}

public sealed record ReferencePreparationResult(byte[]? AudioData, string? ErrorCode, bool IsReady, string Message)
{
    public static ReferencePreparationResult Success(byte[] audioData)
        => new(audioData, null, true, "Reference audio is ready.");

    public static ReferencePreparationResult Failure(string errorCode, string message)
        => new(null, errorCode, false, message);
}