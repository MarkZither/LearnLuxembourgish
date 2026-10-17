using LearnLuxembourgish.Shared.Models;

namespace LearnLuxembourgish.Shared.Services;

public sealed class ReferenceAudioPreparationService
{
    private readonly IReferenceAudioCacheService _referenceAudioCacheService;
    private readonly IReferenceAudioSourceService _referenceAudioSourceService;

    public ReferenceAudioPreparationService(
        IReferenceAudioCacheService referenceAudioCacheService,
        IReferenceAudioSourceService referenceAudioSourceService)
    {
        _referenceAudioCacheService = referenceAudioCacheService;
        _referenceAudioSourceService = referenceAudioSourceService;
    }

    public async Task<ReferencePreparationResult> PrepareAsync(
        PronunciationComparisonRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.PromptId))
        {
            return ReferencePreparationResult.Failure("InvalidPrompt", "The prompt is missing. Please choose a valid exercise.");
        }

        if (request.ReferenceAudio is not null)
        {
            return ReferencePreparationResult.Success(await ReadBytesAsync(request.ReferenceAudio, cancellationToken));
        }

        var cacheKey = await _referenceAudioCacheService.GetCacheKeyAsync(
            request.PromptId,
            request.PromptText,
            "default",
            "v1",
            cancellationToken);

        var cached = await _referenceAudioCacheService.GetAsync(cacheKey, cancellationToken);
        if (cached is not null && cached.Length > 0)
        {
            return ReferencePreparationResult.Success(cached);
        }

        var reference = await _referenceAudioSourceService.GetReferenceAudioAsync(request.PromptId, cancellationToken);
        if (reference is null)
        {
            return ReferencePreparationResult.Failure("ReferenceUnavailable", "The reference audio is not available right now. Please try again.");
        }

        await _referenceAudioCacheService.SaveAsync(cacheKey, reference.Value.AudioData, cancellationToken);
        return ReferencePreparationResult.Success(reference.Value.AudioData);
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

public sealed record ReferencePreparationResult(byte[]? AudioData, string? ErrorCode, bool IsReady, string Message)
{
    public static ReferencePreparationResult Success(byte[] audioData)
        => new(audioData, null, true, "Reference audio is ready.");

    public static ReferencePreparationResult Failure(string errorCode, string message)
        => new(null, errorCode, false, message);
}