using LearnLuxembourgish.Shared.Models;
using LearnLuxembourgish.Shared.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace LearnLuxembourgish.Tests;

public sealed class PronunciationCaptureLifecycleTests
{
    [Fact]
    public async Task PlatformCapture_ReturnsCanonicalWavFromNativeBackendWithoutSyntheticFallback()
    {
        var expectedPcm = GeneratePcm(22050, 0.2d, amplitude: 10000);
        var backend = new FakeBackend(AudioPreprocessingService.EncodePcm16Wav(expectedPcm));
        var service = CreateService(backend, maxDurationSeconds: 12, maxBytes: 1024 * 1024);

        Assert.True(await service.StartRecordingAsync());
        await using var stream = await service.StopRecordingAsync();
        var bytes = await ReadAllAsync(stream);
        var canonical = new AudioPreprocessingService().Canonicalize(bytes);

        Assert.NotNull(stream);
        Assert.Equal(1, backend.StartCalls);
        Assert.Equal(1, backend.StopCalls);
        Assert.Equal(16000, canonical.SampleRate);
        Assert.Contains(canonical.PcmAudio, value => value != 0);
    }

    [Fact]
    public async Task PlatformCapture_StopsAutomaticallyAtDurationLimitAndRetainsOneBoundedResult()
    {
        var backend = new FakeBackend(AudioPreprocessingService.EncodePcm16Wav(GeneratePcm(16000, 0.1d)));
        var service = CreateService(backend, maxDurationSeconds: 0.05, maxBytes: 1024 * 1024);

        Assert.True(await service.StartRecordingAsync());
        await WaitUntilAsync(() => !backend.IsRecording);

        Assert.False(await service.IsRecordingAsync());
        await using var stream = await service.StopRecordingAsync();
        Assert.NotNull(stream);
        Assert.Equal(1, backend.StopCalls);
    }

    [Fact]
    public async Task PlatformCapture_DisposeStopsNativeBackendAndClearsCachedAudio()
    {
        var backend = new FakeBackend(AudioPreprocessingService.EncodePcm16Wav(GeneratePcm(16000, 0.1d)));
        var service = CreateService(backend, maxDurationSeconds: 12, maxBytes: 1024 * 1024);
        await service.StartRecordingAsync();

        await service.DisposeAsync();

        Assert.True(backend.Disposed);
        Assert.Equal(1, backend.StopCalls);
        Assert.False(backend.IsRecording);
    }

    [Fact]
    public async Task PlatformCapture_RejectsCanonicalOutputOverConfiguredByteLimit()
    {
        var backend = new FakeBackend(AudioPreprocessingService.EncodePcm16Wav(GeneratePcm(16000, 0.1d)));
        var service = CreateService(backend, maxDurationSeconds: 12, maxBytes: 100);
        await service.StartRecordingAsync();

        var stream = await service.StopRecordingAsync();

        Assert.Null(stream);
    }

    [Fact]
    public async Task PlatformCapture_ContinuesDurationCleanupAfterStartTokenIsCancelled()
    {
        var backend = new FakeBackend(AudioPreprocessingService.EncodePcm16Wav(GeneratePcm(16000, 0.1d)));
        var service = CreateService(backend, maxDurationSeconds: 0.05, maxBytes: 1024 * 1024);
        using var startCancellation = new CancellationTokenSource();

        Assert.True(await service.StartRecordingAsync(startCancellation.Token));
        startCancellation.Cancel();
        await WaitUntilAsync(() => !backend.IsRecording);

        Assert.False(await service.IsRecordingAsync());
        Assert.Equal(1, backend.StopCalls);
    }

    [Fact]
    public async Task PlatformCapture_StopWithCancelledCallerStillReleasesNativeRecording()
    {
        var backend = new FakeBackend(AudioPreprocessingService.EncodePcm16Wav(GeneratePcm(16000, 0.1d)));
        var service = CreateService(backend, maxDurationSeconds: 12, maxBytes: 1024 * 1024);
        using var stopCancellation = new CancellationTokenSource();
        await service.StartRecordingAsync();
        stopCancellation.Cancel();

        await using var stream = await service.StopRecordingAsync(stopCancellation.Token);

        Assert.NotNull(stream);
        Assert.False(backend.IsRecording);
        Assert.Equal(1, backend.StopCalls);
    }

    private static PlatformRecordingCaptureService CreateService(
        IPlatformAudioCaptureBackend backend,
        double maxDurationSeconds,
        int maxBytes)
        => new(
            backend,
            new AudioPreprocessingService(),
            Options.Create(new PronunciationComparisonOptions
            {
                MaxRecordingDurationSeconds = maxDurationSeconds,
                MaxRecordingBytes = maxBytes
            }),
            NullLogger<PlatformRecordingCaptureService>.Instance);

    private static async Task<byte[]> ReadAllAsync(Stream? stream)
    {
        Assert.NotNull(stream);
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);
        return copy.ToArray();
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(2);
        while (!condition() && DateTime.UtcNow < deadline)
        {
            await Task.Delay(10);
        }

        Assert.True(condition(), "The expected asynchronous state transition did not occur.");
    }

    private static byte[] GeneratePcm(int sampleRate, double durationSeconds, short amplitude = 8000)
    {
        var pcm = new byte[(int)(sampleRate * durationSeconds) * sizeof(short)];
        for (var index = 0; index < pcm.Length / sizeof(short); index++)
        {
            var sample = (short)(Math.Sin(2 * Math.PI * 220 * index / sampleRate) * amplitude);
            BitConverter.GetBytes(sample).CopyTo(pcm, index * sizeof(short));
        }

        return pcm;
    }

    private sealed class FakeBackend(byte[] wav) : IPlatformAudioCaptureBackend
    {
        public bool IsRecording { get; private set; }
        public bool Disposed { get; private set; }
        public int StartCalls { get; private set; }
        public int StopCalls { get; private set; }

        public ValueTask<bool> StartAsync(CancellationToken cancellationToken = default)
        {
            StartCalls++;
            IsRecording = true;
            return ValueTask.FromResult(true);
        }

        public ValueTask<Stream?> StopAsync(CancellationToken cancellationToken = default)
        {
            StopCalls++;
            IsRecording = false;
            return ValueTask.FromResult<Stream?>(new MemoryStream(wav, writable: false));
        }

        public ValueTask<bool> IsRecordingAsync(CancellationToken cancellationToken = default)
            => ValueTask.FromResult(IsRecording);

        public ValueTask DisposeAsync()
        {
            Disposed = true;
            IsRecording = false;
            return ValueTask.CompletedTask;
        }
    }
}
