using Android.Media;
using LearnLuxembourgish.Shared.Models;
using LearnLuxembourgish.Shared.Services;
using Microsoft.Extensions.Options;

namespace LearnLuxembourgish.Mobile.Services;

internal sealed class AndroidAudioCaptureBackend : IPlatformAudioCaptureBackend
{
    private const int SampleRate = AudioPreprocessingService.DefaultTargetSampleRate;
    private readonly int _maximumBytes;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private AudioRecord? _recorder;
    private CancellationTokenSource? _captureCts;
    private Task? _captureTask;
    private MemoryStream? _pcmBuffer;
    private bool _disposed;

    public AndroidAudioCaptureBackend(IOptions<PronunciationComparisonOptions> options)
    {
        _maximumBytes = Math.Max(44, options.Value.MaxRecordingBytes);
    }

    public async ValueTask<bool> StartAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (_recorder is not null)
            {
                return _recorder.RecordingState == RecordState.Recording;
            }

            var minimumBufferSize = AudioRecord.GetMinBufferSize(
                SampleRate,
                ChannelIn.Mono,
                Android.Media.Encoding.Pcm16bit);
            if (minimumBufferSize <= 0)
            {
                return false;
            }

            var bufferSize = Math.Max(minimumBufferSize, 4096);
            var recorder = new AudioRecord(
                AudioSource.VoiceRecognition,
                SampleRate,
                ChannelIn.Mono,
                Android.Media.Encoding.Pcm16bit,
                bufferSize);

            try
            {
                if (recorder.State != Android.Media.State.Initialized)
                {
                    return false;
                }

                recorder.StartRecording();
                if (recorder.RecordingState != RecordState.Recording)
                {
                    return false;
                }

                var pcmBuffer = new MemoryStream(Math.Min(_maximumBytes, 1024 * 1024));
                var captureCts = new CancellationTokenSource();
                _recorder = recorder;
                _pcmBuffer = pcmBuffer;
                _captureCts = captureCts;
                _captureTask = Task.Run(
                    () => CaptureAsync(recorder, pcmBuffer, bufferSize, captureCts.Token),
                    CancellationToken.None);
                return true;
            }
            finally
            {
                if (!ReferenceEquals(_recorder, recorder))
                {
                    recorder.Release();
                    recorder.Dispose();
                }
            }
        }
        catch (Java.Lang.IllegalStateException)
        {
            return false;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask<System.IO.Stream?> StopAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(CancellationToken.None);
        try
        {
            return _disposed ? null : await StopCoreAsync();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask<bool> IsRecordingAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(CancellationToken.None);
        try
        {
            return !_disposed && _recorder?.RecordingState == RecordState.Recording;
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
            await StopCoreAsync();
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<System.IO.Stream?> StopCoreAsync()
    {
        var recorder = _recorder;
        var captureTask = _captureTask;
        var buffer = _pcmBuffer;
        if (recorder is null || captureTask is null || buffer is null)
        {
            ReleaseRecorder();
            return null;
        }

        _captureCts?.Cancel();
        StopRecorder(recorder);

        try
        {
            try
            {
                await captureTask;
            }
            catch (OperationCanceledException)
            {
            }
            catch (Java.Lang.IllegalStateException)
            {
            }

            var pcm = buffer.ToArray();
            return pcm.Length == 0
                ? null
                : new MemoryStream(AudioPreprocessingService.EncodePcm16Wav(pcm), writable: false);
        }
        finally
        {
            ReleaseRecorder();
        }
    }

    private async Task CaptureAsync(
        AudioRecord recorder,
        MemoryStream buffer,
        int bufferSize,
        CancellationToken cancellationToken)
    {
        var readBuffer = new byte[Math.Max(2, bufferSize)];

        while (!cancellationToken.IsCancellationRequested)
        {
            int bytesRead;
            try
            {
                bytesRead = recorder.Read(readBuffer, 0, readBuffer.Length);
            }
            catch (Java.Lang.IllegalStateException)
            {
                return;
            }

            if (bytesRead < 0)
            {
                return;
            }

            if (bytesRead == 0)
            {
                await Task.Yield();
                continue;
            }

            var remaining = _maximumBytes - 44 - buffer.Length;
            if (remaining <= 1)
            {
                StopRecorder(recorder);
                return;
            }

            var bytesToWrite = Math.Min(bytesRead, (int)remaining & ~1);
            if (bytesToWrite > 0)
            {
                buffer.Write(readBuffer, 0, bytesToWrite);
            }
        }
    }

    private static void StopRecorder(AudioRecord recorder)
    {
        try
        {
            recorder.Stop();
        }
        catch (Java.Lang.IllegalStateException)
        {
        }
    }

    private void ReleaseRecorder()
    {
        _captureCts?.Dispose();
        if (_pcmBuffer is not null)
        {
            Array.Clear(_pcmBuffer.GetBuffer());
            _pcmBuffer.Dispose();
        }

        _recorder?.Release();
        _recorder?.Dispose();
        _captureCts = null;
        _captureTask = null;
        _pcmBuffer = null;
        _recorder = null;
    }
}
