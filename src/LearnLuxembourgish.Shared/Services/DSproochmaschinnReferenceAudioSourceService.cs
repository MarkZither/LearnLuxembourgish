namespace LearnLuxembourgish.Shared.Services;

public sealed class DSproochmaschinnReferenceAudioSourceService : IReferenceAudioSourceService
{
    private readonly ISproochmaschinnService _sproochmaschinnService;

    public DSproochmaschinnReferenceAudioSourceService(ISproochmaschinnService sproochmaschinnService)
    {
        _sproochmaschinnService = sproochmaschinnService;
    }

    public async Task<(byte[] AudioData, string ContentType)?> GetReferenceAudioAsync(
        string referenceId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(referenceId))
        {
            throw new ArgumentException("A reference identifier is required.", nameof(referenceId));
        }

        return await _sproochmaschinnService.GenerateAudioAsync(referenceId, cancellationToken);
    }
}
