namespace LearnLuxembourgish.Shared.Services;

public interface IRecordingCaptureService
{
    ValueTask<bool> StartRecordingAsync(CancellationToken cancellationToken = default);

    ValueTask<Stream?> StopRecordingAsync(CancellationToken cancellationToken = default);

    ValueTask<bool> IsRecordingAsync(CancellationToken cancellationToken = default);
}
