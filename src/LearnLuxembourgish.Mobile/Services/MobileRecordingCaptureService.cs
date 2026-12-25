using LearnLuxembourgish.Shared.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.ApplicationModel;

namespace LearnLuxembourgish.Mobile.Services;

public sealed class MobileRecordingCaptureService
    : IRecordingCaptureService, IMicrophonePermissionService, IAsyncDisposable
{
    private readonly PlatformRecordingCaptureService _captureService;
    private readonly ILogger<MobileRecordingCaptureService> _logger;

    public MobileRecordingCaptureService(
        PlatformRecordingCaptureService captureService,
        ILogger<MobileRecordingCaptureService> logger)
    {
        _captureService = captureService;
        _logger = logger;
    }

    public ValueTask<bool> StartRecordingAsync(CancellationToken cancellationToken = default)
        => _captureService.StartRecordingAsync(cancellationToken);

    public ValueTask<Stream?> StopRecordingAsync(CancellationToken cancellationToken = default)
        => _captureService.StopRecordingAsync(cancellationToken);

    public ValueTask<bool> IsRecordingAsync(CancellationToken cancellationToken = default)
        => _captureService.IsRecordingAsync(cancellationToken);

    public async ValueTask<bool> IsPermissionGrantedAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var status = await Permissions.CheckStatusAsync<Permissions.Microphone>();
        return status == PermissionStatus.Granted;
    }

    public async ValueTask<bool> RequestPermissionAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var status = await Permissions.RequestAsync<Permissions.Microphone>();
        var granted = status == PermissionStatus.Granted;
        if (!granted)
        {
            _logger.LogWarning("Mobile microphone permission was not granted. State: {PermissionState}", status);
        }

        return granted;
    }

    public ValueTask DisposeAsync() => _captureService.DisposeAsync();
}
