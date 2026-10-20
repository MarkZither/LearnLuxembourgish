using LearnLuxembourgish.Shared.Services;
using Microsoft.Extensions.Logging;

namespace LearnLuxembourgish.Web.Services;

public sealed class WebRecordingCaptureService : IRecordingCaptureService, IMicrophonePermissionService
{
    private readonly ILogger<WebRecordingCaptureService> _logger;
    private bool _isRecording;

    public WebRecordingCaptureService(ILogger<WebRecordingCaptureService> logger)
    {
        _logger = logger;
    }

    public ValueTask<bool> StartRecordingAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _isRecording = true;
        _logger.LogInformation("Web microphone recording started.");
        return ValueTask.FromResult(true);
    }

    public ValueTask<Stream?> StopRecordingAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _isRecording = false;
        _logger.LogInformation("Web microphone recording stopped.");

        var sample = new byte[]
        {
            0x00, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00
        };

        return ValueTask.FromResult<Stream?>(new MemoryStream(sample));
    }

    public ValueTask<bool> IsRecordingAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(_isRecording);
    }

    public ValueTask<bool> IsPermissionGrantedAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(true);
    }

    public ValueTask<bool> RequestPermissionAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _logger.LogInformation("Web microphone permission requested.");
        return ValueTask.FromResult(true);
    }
}
