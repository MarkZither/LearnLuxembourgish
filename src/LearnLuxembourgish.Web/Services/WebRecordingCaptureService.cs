using LearnLuxembourgish.Shared.Models;
using LearnLuxembourgish.Shared.Services;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;

namespace LearnLuxembourgish.Web.Services;

public sealed class WebRecordingCaptureService
    : IRecordingCaptureService, IMicrophonePermissionService, IAsyncDisposable
{
    private const string ModulePath = "./js/web-recording-capture.js";

    private readonly IJSRuntime _jsRuntime;
    private readonly ILogger<WebRecordingCaptureService> _logger;
    private readonly string _sessionKey = Guid.NewGuid().ToString("N");
    private IJSObjectReference? _module;
    private bool _isRecording;
    private readonly int _maximumDurationMilliseconds;
    private readonly long _maximumRecordingBytes;

    public WebRecordingCaptureService(
        IJSRuntime jsRuntime,
        ILogger<WebRecordingCaptureService> logger)
        : this(jsRuntime, logger, Options.Create(new PronunciationComparisonOptions()))
    {
    }

    public WebRecordingCaptureService(
        IJSRuntime jsRuntime,
        ILogger<WebRecordingCaptureService> logger,
        IOptions<PronunciationComparisonOptions> options)
    {
        _jsRuntime = jsRuntime;
        _logger = logger;
        _maximumDurationMilliseconds = checked((int)Math.Ceiling(options.Value.MaxRecordingDurationSeconds * 1000));
        _maximumRecordingBytes = Math.Max(44, options.Value.MaxRecordingBytes);
    }

    public async ValueTask<bool> StartRecordingAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var module = await GetModuleAsync(cancellationToken);
            _isRecording = await module.InvokeAsync<bool>(
                "startRecording",
                cancellationToken,
                _sessionKey,
                _maximumDurationMilliseconds,
                _maximumRecordingBytes);

            return _isRecording;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (IsJavaScriptFailure(ex))
        {
            _isRecording = false;
            _logger.LogWarning(ex, "Web microphone recording could not start for session {SessionKey}.", _sessionKey);
            return false;
        }
    }

    public async ValueTask<Stream?> StopRecordingAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var module = await GetModuleAsync(cancellationToken);
            var streamReference = await module.InvokeAsync<IJSStreamReference?>(
                "stopRecording",
                cancellationToken,
                _sessionKey);

            _isRecording = false;
            if (streamReference is null)
            {
                return null;
            }

            await using var javascriptStream = await streamReference.OpenReadStreamAsync(
                _maximumRecordingBytes,
                cancellationToken);
            var recordingStream = new MemoryStream();
            await javascriptStream.CopyToAsync(recordingStream, cancellationToken);

            if (recordingStream.Length == 0)
            {
                await recordingStream.DisposeAsync();
                return null;
            }

            recordingStream.Position = 0;
            return recordingStream;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (IsJavaScriptFailure(ex) || ex is IOException)
        {
            _isRecording = false;
            _logger.LogWarning(ex, "Web microphone recording could not be finalized for session {SessionKey}.", _sessionKey);
            return null;
        }
    }

    public async ValueTask<bool> IsRecordingAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var module = await GetModuleAsync(cancellationToken);
            _isRecording = await module.InvokeAsync<bool>(
                "isRecording",
                cancellationToken,
                _sessionKey);
            return _isRecording;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (IsJavaScriptFailure(ex))
        {
            _isRecording = false;
            _logger.LogWarning(ex, "Web microphone recording state could not be queried for session {SessionKey}.", _sessionKey);
            return false;
        }
    }

    public async ValueTask<bool> IsPermissionGrantedAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var module = await GetModuleAsync(cancellationToken);
            var state = await module.InvokeAsync<string?>(
                "getMicrophonePermissionState",
                cancellationToken);
            return string.Equals(state, "granted", StringComparison.OrdinalIgnoreCase);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (IsJavaScriptFailure(ex))
        {
            _logger.LogWarning(ex, "Web microphone permission state could not be queried for session {SessionKey}.", _sessionKey);
            return false;
        }
    }

    public async ValueTask<bool> RequestPermissionAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var module = await GetModuleAsync(cancellationToken);
            return await module.InvokeAsync<bool>(
                "requestMicrophonePermission",
                cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (IsJavaScriptFailure(ex))
        {
            _logger.LogWarning(ex, "Web microphone permission request failed for session {SessionKey}.", _sessionKey);
            return false;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is null)
        {
            return;
        }

        try
        {
            await _module.InvokeVoidAsync("disposeSession", _sessionKey);
            await _module.DisposeAsync();
        }
        catch (Exception ex) when (IsJavaScriptFailure(ex))
        {
            _logger.LogDebug(ex, "Web recording session {SessionKey} was already disconnected during disposal.", _sessionKey);
        }
    }

    private async ValueTask<IJSObjectReference> GetModuleAsync(CancellationToken cancellationToken)
    {
        return _module ??= await _jsRuntime.InvokeAsync<IJSObjectReference>(
            "import",
            cancellationToken,
            ModulePath);
    }

    private static bool IsJavaScriptFailure(Exception exception)
        => exception is JSException or JSDisconnectedException or InvalidOperationException;
}
