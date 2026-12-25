using LearnLuxembourgish.Shared.Models;
using LearnLuxembourgish.Shared.Services;

namespace LearnLuxembourgish.Tests;

public sealed class PronunciationAudioCanonicalizationTests
{
    [Fact]
    public void Canonicalize_ResamplesObserved22050HzReferenceTo16000Hz()
    {
        var source = GenerateMonoPcm(22050, 1d, 220d, amplitude: 12000);
        var wav = EncodeWav(source, 22050, channels: 1, format: 1, bitsPerSample: 16);

        var result = new AudioPreprocessingService().Canonicalize(wav);

        Assert.Equal(16000, result.SampleRate);
        Assert.Equal(1, result.Channels);
        Assert.Equal(16, result.BitsPerSample);
        Assert.Equal(16000, result.SampleCount);
        Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(result.ToWav(), 0, 4));
    }

    [Fact]
    public void Canonicalize_MixesStereoChannelsDeterministically()
    {
        var stereo = new byte[2 * 2 * sizeof(short)];
        WriteSample(stereo, 0, 1000);
        WriteSample(stereo, 2, 3000);
        WriteSample(stereo, 4, 1000);
        WriteSample(stereo, 6, 3000);
        var wav = EncodeWav(stereo, 16000, channels: 2, format: 1, bitsPerSample: 16);

        var result = new AudioPreprocessingService().Canonicalize(wav);

        Assert.Equal(2, result.SampleCount);
        Assert.Equal(2000, ReadSample(result.PcmAudio, 0));
        Assert.Equal(2000, ReadSample(result.PcmAudio, 2));
    }

    [Fact]
    public void Canonicalize_RejectsTruncatedRiffBounds()
    {
        var wav = EncodeWav(GenerateMonoPcm(16000, 1d, 180d), 16000);

        var exception = Assert.Throws<PronunciationAudioFormatException>(
            () => new AudioPreprocessingService().Canonicalize(wav[..^1]));

        Assert.Contains("file length", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("ID3", "container")]
    [InlineData("OggS", "container")]
    [InlineData("fLaC", "container")]
    public void Canonicalize_RejectsCompressedNonWavBytes(string prefix, string diagnostic)
    {
        var bytes = System.Text.Encoding.ASCII.GetBytes(prefix).Concat(new byte[32]).ToArray();

        var exception = Assert.Throws<PronunciationAudioFormatException>(
            () => new AudioPreprocessingService().Canonicalize(bytes));

        Assert.Contains(diagnostic, exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(3, 1, 16, "encoding")]
    [InlineData(1, 0, 16, "channel")]
    [InlineData(1, 1, 24, "bit depth")]
    public void Canonicalize_RejectsUnsupportedPcmMetadata(
        ushort format,
        ushort channels,
        ushort bitsPerSample,
        string diagnostic)
    {
        var pcmLength = bitsPerSample / 8 * Math.Max(1, (int)channels) * 100;
        var wav = EncodeWav(new byte[pcmLength], 16000, channels, format, bitsPerSample);

        var exception = Assert.Throws<PronunciationAudioFormatException>(
            () => new AudioPreprocessingService().Canonicalize(wav));

        Assert.Contains(diagnostic, exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Scorer_RejectsCompressedBytesInsteadOfRawScoringThem()
    {
        var compressed = System.Text.Encoding.ASCII.GetBytes("OggS").Concat(new byte[128]).ToArray();

        var exception = Assert.Throws<PronunciationAudioFormatException>(
            () => new LocalPronunciationScoringService().Score(compressed, compressed));

        Assert.Contains("RIFF/WAVE", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SpeechLikeCleanAndLightNoiseRecordingsRemainValidWithTimingVariation()
    {
        var reference = GenerateSpeechLikeWav(pace: 1d, noiseAmplitude: 0);
        var learner = GenerateSpeechLikeWav(pace: 1.18d, noiseAmplitude: 70);
        var scorer = new LocalPronunciationScoringService();

        var result = scorer.Score(reference, learner);

        Assert.True(result.IsValid);
        Assert.InRange(result.OverallScore, 0d, 100d);
        Assert.True(result.OverallScore > 0d);
    }

    [Fact]
    public async Task ReferencePreparation_RejectsCompressedProviderMediaExplicitly()
    {
        var source = new FixedReferenceSource(
            System.Text.Encoding.ASCII.GetBytes("OggS").Concat(new byte[64]).ToArray(),
            "audio/ogg");
        var service = new ReferenceAudioPreparationService(new ReferenceAudioCacheService(), source);

        var result = await service.PrepareAsync(
            new PronunciationComparisonRequest("prompt", "Moien", null, null));

        Assert.False(result.IsReady);
        Assert.Equal("UnsupportedReferenceAudio", result.ErrorCode);
        Assert.Contains("Only PCM WAV", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static byte[] GenerateSpeechLikeWav(double pace, short noiseAmplitude)
    {
        const int sampleRate = 16000;
        var duration = 1.4d * pace;
        var samples = new byte[(int)(sampleRate * duration) * sizeof(short)];
        for (var index = 0; index < samples.Length / sizeof(short); index++)
        {
            var time = index / (double)sampleRate;
            var relative = time / duration;
            var speech = relative is >= 0.05d and < 0.35d
                or >= 0.5d and < 0.78d;
            var sample = speech
                ? (short)(Math.Sin(2 * Math.PI * 190 * time) * 9000
                    + Math.Sin(2 * Math.PI * 380 * time) * 2200)
                : (short)(Math.Sin(2 * Math.PI * 5900 * time) * noiseAmplitude);
            WriteSample(samples, index * sizeof(short), sample);
        }

        return EncodeWav(samples, sampleRate);
    }

    private static byte[] GenerateMonoPcm(int sampleRate, double duration, double frequency, short amplitude = 10000)
    {
        var pcm = new byte[(int)(sampleRate * duration) * sizeof(short)];
        for (var index = 0; index < pcm.Length / sizeof(short); index++)
        {
            var sample = (short)(Math.Sin(2 * Math.PI * frequency * index / sampleRate) * amplitude);
            WriteSample(pcm, index * sizeof(short), sample);
        }

        return pcm;
    }

    private static byte[] EncodeWav(
        byte[] pcm,
        int sampleRate,
        ushort channels = 1,
        ushort format = 1,
        ushort bitsPerSample = 16)
    {
        var blockAlign = (ushort)(channels * (bitsPerSample / 8));
        var wav = new byte[44 + pcm.Length];
        System.Text.Encoding.ASCII.GetBytes("RIFF").CopyTo(wav, 0);
        BitConverter.GetBytes(36 + pcm.Length).CopyTo(wav, 4);
        System.Text.Encoding.ASCII.GetBytes("WAVE").CopyTo(wav, 8);
        System.Text.Encoding.ASCII.GetBytes("fmt ").CopyTo(wav, 12);
        BitConverter.GetBytes(16).CopyTo(wav, 16);
        BitConverter.GetBytes(format).CopyTo(wav, 20);
        BitConverter.GetBytes(channels).CopyTo(wav, 22);
        BitConverter.GetBytes(sampleRate).CopyTo(wav, 24);
        BitConverter.GetBytes(sampleRate * blockAlign).CopyTo(wav, 28);
        BitConverter.GetBytes(blockAlign).CopyTo(wav, 32);
        BitConverter.GetBytes(bitsPerSample).CopyTo(wav, 34);
        System.Text.Encoding.ASCII.GetBytes("data").CopyTo(wav, 36);
        BitConverter.GetBytes(pcm.Length).CopyTo(wav, 40);
        pcm.CopyTo(wav, 44);
        return wav;
    }

    private static void WriteSample(byte[] data, int offset, short value)
        => BitConverter.GetBytes(value).CopyTo(data, offset);

    private static short ReadSample(byte[] data, int offset)
        => BitConverter.ToInt16(data, offset);

    private sealed class FixedReferenceSource(byte[] data, string contentType) : IReferenceAudioSourceService
    {
        public Task<(byte[] AudioData, string ContentType)?> GetReferenceAudioAsync(
            string referenceId,
            string referenceText,
            CancellationToken cancellationToken = default)
            => Task.FromResult<(byte[] AudioData, string ContentType)?>((data, contentType));
    }
}
