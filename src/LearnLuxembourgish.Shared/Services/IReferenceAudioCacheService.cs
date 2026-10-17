namespace LearnLuxembourgish.Shared.Services;

public interface IReferenceAudioCacheService
{
    ValueTask<string> GetCacheKeyAsync(
        string promptIdentifier,
        string referenceText,
        string selectedVoice,
        string audioFormatVersion,
        CancellationToken cancellationToken = default);

    Task<byte[]?> GetAsync(
        string cacheKey,
        CancellationToken cancellationToken = default);

    Task<bool> TryGetAsync(
        string cacheKey,
        CancellationToken cancellationToken = default);

    Task SaveAsync(
        string cacheKey,
        byte[] audioData,
        CancellationToken cancellationToken = default);
}
