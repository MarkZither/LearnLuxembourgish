namespace LearnLuxembourgish.Shared.Services;

public interface IReferenceAudioSourceService
{
    Task<(byte[] AudioData, string ContentType)?> GetReferenceAudioAsync(
        string referenceId,
        string referenceText,
        CancellationToken cancellationToken = default);
}
