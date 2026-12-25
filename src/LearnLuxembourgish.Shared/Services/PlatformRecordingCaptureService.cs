using LearnLuxembourgish.Shared.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LearnLuxembourgish.Shared.Services;

public interface IPlatformAudioCaptureBackend : IAsyncDisposable
{
    ValueTask<bool> StartAsync(CancellationToken cancellationToken = default);

    ValueTask<Stream?> StopAsync(CancellationToken cancellationToken = default);

    ValueTask<bool> IsRecordingAsync(CancellationToken cancellationToken = default);
}

public sealed class PlatformRecordingCaptureService : IRecordingCaptureService, IAsyncDisposable
{
    private readonly IPlatformAudioCaptureBackend _backend;
    private readonly AudioPreprocessingService _audioPreprocessingService;
    private readonly ILogger<PlatformRecordingCaptureService> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly TimeSpan _maximumDuration;
    private readonly int _maximumBytes;
    private CancellationTokenSource? _durationCts;
    private Task? _durationTask;
    private byte[]? _capturedWav;
    private bool _isRecording;
    private bool _disposed;

    public PlatformRecordingCaptureService(
        IPlatformAudioCaptureBackend backend,
        AudioPreprocessingService audioPreprocessingService,
        IOptions<PronunciationComparisonOptions> options,
        ILogger<PlatformRecordingCaptureService> logger)
    {
        _backend = backend;
        _audioPreprocessingService = audioPreprocessingService;
        _logger = logger;
        _maximumDuration = TimeSpan.FromSeconds(Math.Max(0.1d, options.Value.MaxRecordingDurationSeconds));
        _maximumBytes = Math.Max(44, options.Value.MaxRecordingBytes);
    }

    public async ValueTask<bool> StartRecordingAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (_isRecording)
            {
                return true;
            }

            ClearCapturedAudio();
            var started = await _backend.StartAsync(cancellationToken);
            if (!started)
            {
                _isRecording = false;
                return false;
            }

            _isRecording = true;
            _durationCts = new CancellationTokenSource();
            _durationTask = StopAtDurationLimitAsync(_durationCts.Token);
            return true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _isRecording = false;
            _logger.LogWarning(ex, "Native microphone recording could not start.");
            return false;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask<Stream?> StopRecordingAsync(CancellationToken cancellationToken = default)
    {
        // Once stop is requested, native resources must be released even if the caller is canceled.
        await _gate.WaitAsync(CancellationToken.None);
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (!_isRecording)
            {
                return _capturedWav is { Length: > 0 }
                    ? new MemoryStream(_capturedWav.ToArray(), writable: false)
                    : null;
            }

            _isRecording = false;
            CancelDurationMonitor();

            await using var captured = await _backend.StopAsync(CancellationToken.None);
            if (captured is null)
            {
                ClearCapturedAudio();
                return null;
            }

            var canonical = _audioPreprocessingService.Canonicalize(captured, CancellationToken.None);
            var wav = canonical.ToWav();
            if (wav.Length > _maximumBytes)
            {
                Array.Clear(wav);
                _logger.LogWarning("Native recording exceeded the configured size limit.");
                return null;
            }

            _capturedWav = wav;
            return new MemoryStream(wav.ToArray(), writable: false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _isRecording = false;
            ClearCapturedAudio();
            _logger.LogWarning(ex, "Native microphone recording could not be finalized safely.");
            return null;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask<bool> IsRecordingAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return _isRecording && await _backend.IsRecordingAsync(cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        await _gate.WaitAsync(CancellationToken.None);
        try
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _isRecording = false;
            CancelDurationMonitor();
            ClearCapturedAudio();
            try
            {
                await _backend.StopAsync(CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Native microphone recording could not be stopped during disposal.");
            }
        }
        finally
        {
            _gate.Release();
        }

        await _backend.DisposeAsync();
    }

    private async Task StopAtDurationLimitAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(_maximumDuration, cancellationToken);
            await StopRecordingAsync();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Native recording duration limit cleanup failed.");
        }
    }

    private void CancelDurationMonitor()
    {
        _durationCts?.Cancel();
        _durationCts?.Dispose();
        _durationCts = null;
        _durationTask = null;
    }

    private void ClearCapturedAudio()
    {
        if (_capturedWav is not null)
        {
            Array.Clear(_capturedWav);
            _capturedWav = null;
        }
    }
}
