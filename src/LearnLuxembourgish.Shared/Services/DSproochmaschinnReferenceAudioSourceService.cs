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
        string referenceText,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(referenceId))
        {
            throw new ArgumentException("A reference identifier is required.", nameof(referenceId));
        }

        if (string.IsNullOrWhiteSpace(referenceText))
        {
            throw new ArgumentException("Reference text is required.", nameof(referenceText));
        }

        return await _sproochmaschinnService.GenerateAudioAsync(referenceText, cancellationToken);
    }
}
