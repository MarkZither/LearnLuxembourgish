using LearnLuxembourgish.Shared.Models;
using LearnLuxembourgish.Shared.Services;
using Microsoft.Extensions.Options;
using Windows.Media.Capture;
using Windows.Media.MediaProperties;
using Windows.Storage.Streams;

namespace LearnLuxembourgish.Mobile.Services;

internal sealed class WindowsAudioCaptureBackend : IPlatformAudioCaptureBackend
{
    private readonly int _maximumBytes;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private MediaCapture? _capture;
    private InMemoryRandomAccessStream? _stream;
    private bool _isRecording;
    private bool _disposed;

    public WindowsAudioCaptureBackend(IOptions<PronunciationComparisonOptions> options)
    {
        _maximumBytes = Math.Max(44, options.Value.MaxRecordingBytes);
    }

    public async ValueTask<bool> StartAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (_capture is not null)
            {
                return _isRecording;
            }

            var capture = new MediaCapture();
            InMemoryRandomAccessStream? stream = null;
            try
            {
                await capture.InitializeAsync(new MediaCaptureInitializationSettings
                {
                    StreamingCaptureMode = StreamingCaptureMode.Audio,
                    MediaCategory = MediaCategory.Speech
                }).AsTask(cancellationToken);

                var profile = MediaEncodingProfile.CreateWav(AudioEncodingQuality.High);
                profile.Audio.ChannelCount = 1;
                profile.Audio.SampleRate = AudioPreprocessingService.DefaultTargetSampleRate;
                profile.Audio.BitsPerSample = 16;

                stream = new InMemoryRandomAccessStream();
                await capture.StartRecordToStreamAsync(profile, stream).AsTask(cancellationToken);
                _capture = capture;
                _stream = stream;
                _isRecording = true;
                return true;
            }
            catch
            {
                stream?.Dispose();
                capture.Dispose();
                throw;
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            ReleaseCapture();
            return false;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask<Stream?> StopAsync(CancellationToken cancellationToken = default)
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
            return !_disposed && _isRecording;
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

    private async Task<Stream?> StopCoreAsync()
    {
        var capture = _capture;
        var stream = _stream;
        if (capture is null || stream is null)
        {
            ReleaseCapture();
            return null;
        }

        try
        {
            if (_isRecording)
            {
                await capture.StopRecordAsync().AsTask();
                _isRecording = false;
            }

            if (stream.Size is 0 or > int.MaxValue || stream.Size > (ulong)_maximumBytes)
            {
                return null;
            }

            using var reader = new DataReader(stream.GetInputStreamAt(0));
            var bytes = new byte[checked((int)stream.Size)];
            await reader.LoadAsync((uint)bytes.Length).AsTask();
            reader.ReadBytes(bytes);
            return new MemoryStream(bytes, writable: false);
        }
        finally
        {
            ReleaseCapture();
        }
    }

    private void ReleaseCapture()
    {
        _capture?.Dispose();
        _stream?.Dispose();
        _capture = null;
        _stream = null;
        _isRecording = false;
    }
}
