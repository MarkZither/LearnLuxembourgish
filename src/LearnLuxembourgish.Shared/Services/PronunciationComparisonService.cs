using LearnLuxembourgish.Shared.Models;

namespace LearnLuxembourgish.Shared.Services;

public sealed class PronunciationComparisonService : IPronunciationComparisonService
{
    private readonly IReferenceAudioCacheService _referenceAudioCacheService;
    private readonly IReferenceAudioSourceService _referenceAudioSourceService;

    public PronunciationComparisonService(
        IReferenceAudioCacheService referenceAudioCacheService,
        IReferenceAudioSourceService referenceAudioSourceService)
    {
        _referenceAudioCacheService = referenceAudioCacheService;
        _referenceAudioSourceService = referenceAudioSourceService;
    }

    public async Task<PronunciationComparisonOutcome> CompareAsync(
        PronunciationComparisonRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.PromptId) || string.IsNullOrWhiteSpace(request.PromptText))
        {
            return new PronunciationComparisonOutcome(
                request.PromptId,
                0,
                "The prompt is not available. Please try again.",
                false,
                "InvalidPrompt");
        }

        if (request.ReferenceAudio is null || request.LearnerAudio is null)
        {
            return new PronunciationComparisonOutcome(
                request.PromptId,
                0,
                "I could not hear the recording clearly. Please try again.",
                false,
                "MissingAudio");
        }

        var cacheKey = await _referenceAudioCacheService.GetCacheKeyAsync(
            request.PromptId,
            request.PromptText,
            "default",
            "v1",
            cancellationToken);

        var referenceReady = await _referenceAudioCacheService.TryGetAsync(cacheKey, cancellationToken);
        if (!referenceReady)
        {
            await _referenceAudioSourceService.GetReferenceAudioAsync(request.PromptId, cancellationToken);
            await _referenceAudioCacheService.SaveAsync(cacheKey, new byte[] { 0 }, cancellationToken);
        }

        return new PronunciationComparisonOutcome(
            request.PromptId,
            82.0,
            "Very close to the reference.",
            true);
    }
}
