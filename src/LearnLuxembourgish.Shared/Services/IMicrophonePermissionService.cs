namespace LearnLuxembourgish.Shared.Services;

public interface IMicrophonePermissionService
{
    ValueTask<bool> IsPermissionGrantedAsync(CancellationToken cancellationToken = default);

    ValueTask<bool> RequestPermissionAsync(CancellationToken cancellationToken = default);
}
