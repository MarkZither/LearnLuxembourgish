using System.Buffers.Binary;
using System.Text;

namespace LearnLuxembourgish.Shared.Services;

public sealed class AudioPreprocessingService
{
    public const int DefaultTargetSampleRate = 16000;
    public const int MaximumInputBytes = 20 * 1024 * 1024;

    public AudioPreprocessingResult Preprocess(Stream audioStream, CancellationToken cancellationToken = default)
    {
        var canonical = Canonicalize(audioStream, cancellationToken);
        return PreprocessCanonical(canonical, cancellationToken);
    }

    public AudioCanonicalizationResult Canonicalize(
        Stream audioStream,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(audioStream);
        cancellationToken.ThrowIfCancellationRequested();

        if (!audioStream.CanRead)
        {
            throw new ArgumentException("The source stream is not readable.", nameof(audioStream));
        }

        if (audioStream.CanSeek)
        {
            audioStream.Position = 0;
        }

        using var memoryStream = new MemoryStream();
        CopyTo(audioStream, memoryStream, MaximumInputBytes, cancellationToken);
        return Canonicalize(memoryStream.ToArray(), cancellationToken);
    }

    public AudioCanonicalizationResult Canonicalize(
        byte[] audioData,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(audioData);
        cancellationToken.ThrowIfCancellationRequested();

        if (audioData.Length > MaximumInputBytes)
        {
            throw new PronunciationAudioFormatException(
                $"Audio exceeds the {MaximumInputBytes}-byte input limit.");
        }

        if (audioData.Length < 12
            || !HasAsciiId(audioData, 0, "RIFF")
            || !HasAsciiId(audioData, 8, "WAVE"))
        {
            throw new PronunciationAudioFormatException(
                "Unsupported audio container. Expected a RIFF/WAVE PCM16 file.");
        }

        var declaredRiffSize = ReadUInt32(audioData, 4);
        var riffEnd = 8L + declaredRiffSize;
        if (riffEnd < 12 || riffEnd > audioData.Length)
        {
            throw new PronunciationAudioFormatException(
                "The WAV header declares audio data beyond the available file length.");
        }

        WavFormat? format = null;
        byte[]? data = null;
        var offset = 12L;

        while (offset + 8 <= riffEnd)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var chunkId = ReadAsciiId(audioData, (int)offset);
            var chunkSize = ReadUInt32(audioData, (int)offset + 4);
            var payloadOffset = offset + 8;
            var payloadEnd = payloadOffset + chunkSize;
            var paddedEnd = payloadEnd + (chunkSize & 1);

            if (payloadEnd > riffEnd || paddedEnd > riffEnd)
            {
                throw new PronunciationAudioFormatException(
                    $"The WAV '{chunkId}' chunk exceeds the declared RIFF bounds.");
            }

            if (chunkId == "fmt " && format is null)
            {
                format = ParseFormatChunk(audioData, (int)payloadOffset, chunkSize);
            }
            else if (chunkId == "data" && data is null)
            {
                data = audioData.AsSpan((int)payloadOffset, checked((int)chunkSize)).ToArray();
            }

            offset = paddedEnd;
        }

        if (format is null)
        {
            throw new PronunciationAudioFormatException("The WAV file is missing a valid 'fmt ' chunk.");
        }

        if (data is null)
        {
            throw new PronunciationAudioFormatException("The WAV file is missing a valid 'data' chunk.");
        }

        if (data.Length == 0)
        {
            throw new PronunciationAudioFormatException("The WAV data chunk is empty.");
        }

        if (data.Length % format.BlockAlign != 0)
        {
            throw new PronunciationAudioFormatException(
                "The WAV data length is not aligned to complete PCM sample frames.");
        }

        var pcm = ConvertToCanonicalPcm(data, format, cancellationToken);
        if (pcm.Length == 0 || pcm.Length > MaximumInputBytes)
        {
            throw new PronunciationAudioFormatException(
                "The canonical audio is empty or exceeds the supported memory limit.");
        }

        return new AudioCanonicalizationResult(pcm, 1, DefaultTargetSampleRate, 16);
    }

    public AudioPreprocessingResult PreprocessCanonical(
        AudioCanonicalizationResult canonical,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(canonical);
        cancellationToken.ThrowIfCancellationRequested();

        if (canonical.Channels != 1
            || canonical.SampleRate != DefaultTargetSampleRate
            || canonical.BitsPerSample != 16)
        {
            throw new PronunciationAudioFormatException(
                "The canonical audio contract requires mono 16 kHz PCM16 audio.");
        }

        var trimmedAudio = TrimSilence(canonical.PcmAudio, cancellationToken);
        var normalizedAudio = NormalizeAmplitude(trimmedAudio, cancellationToken);

        return new AudioPreprocessingResult(
            normalizedAudio,
            DefaultTargetSampleRate,
            CalculatePeakLevel(normalizedAudio, cancellationToken));
    }

    public static byte[] ExtractPcmData(byte[] audioData, CancellationToken cancellationToken = default)
        => new AudioPreprocessingService().Canonicalize(audioData, cancellationToken).PcmAudio;

    public static byte[] EncodePcm16Wav(byte[] pcmAudio)
    {
        ArgumentNullException.ThrowIfNull(pcmAudio);
        if (pcmAudio.Length % sizeof(short) != 0)
        {
            throw new ArgumentException("PCM16 audio must contain complete 16-bit samples.", nameof(pcmAudio));
        }

        using var stream = new MemoryStream(44 + pcmAudio.Length);
        using var writer = new BinaryWriter(stream, Encoding.ASCII, leaveOpen: true);
        writer.Write(Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(36 + pcmAudio.Length);
        writer.Write(Encoding.ASCII.GetBytes("WAVE"));
        writer.Write(Encoding.ASCII.GetBytes("fmt "));
        writer.Write(16);
        writer.Write((ushort)1);
        writer.Write((ushort)1);
        writer.Write(DefaultTargetSampleRate);
        writer.Write(DefaultTargetSampleRate * 2);
        writer.Write((ushort)2);
        writer.Write((ushort)16);
        writer.Write(Encoding.ASCII.GetBytes("data"));
        writer.Write(pcmAudio.Length);
        writer.Write(pcmAudio);
        writer.Flush();
        return stream.ToArray();
    }

    public static byte[] TrimSilence(byte[] audioData, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (audioData.Length < 2)
        {
            return audioData;
        }

        var sampleCount = audioData.Length / sizeof(short);
        var startIndex = 0;
        var endIndex = audioData.Length;

        for (var index = 0; index < sampleCount; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (Math.Abs((double)ReadInt16(audioData, index * sizeof(short))) > 32)
            {
                startIndex = index * sizeof(short);
                break;
            }
        }

        for (var index = sampleCount - 1; index >= 0; index--)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (Math.Abs((double)ReadInt16(audioData, index * sizeof(short))) > 32)
            {
                endIndex = (index + 1) * sizeof(short);
                break;
            }
        }

        if (startIndex >= endIndex)
        {
            return Array.Empty<byte>();
        }

        return audioData.AsSpan(startIndex, endIndex - startIndex).ToArray();
    }

    public static byte[] NormalizeAmplitude(byte[] audioData, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (audioData.Length < sizeof(short))
        {
            return audioData;
        }

        var sampleCount = audioData.Length / sizeof(short);
        var peak = 0d;

        for (var index = 0; index < sampleCount; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            peak = Math.Max(peak, Math.Abs((double)ReadInt16(audioData, index * sizeof(short))));
        }

        if (peak <= 0d || peak >= 30000d)
        {
            return audioData;
        }

        var scale = 22000d / peak;
        var normalized = new byte[audioData.Length];

        for (var index = 0; index < sampleCount; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var adjusted = (short)Math.Clamp(ReadInt16(audioData, index * sizeof(short)) * scale, short.MinValue, short.MaxValue);
            BinaryPrimitives.WriteInt16LittleEndian(normalized.AsSpan(index * sizeof(short), sizeof(short)), adjusted);
        }

        return normalized;
    }

    private static WavFormat ParseFormatChunk(byte[] audioData, int offset, uint chunkSize)
    {
        if (chunkSize < 16)
        {
            throw new PronunciationAudioFormatException("The WAV 'fmt ' chunk is truncated.");
        }

        var format = ReadUInt16(audioData, offset);
        var channels = ReadUInt16(audioData, offset + 2);
        var sampleRate = ReadUInt32(audioData, offset + 4);
        var byteRate = ReadUInt32(audioData, offset + 8);
        var blockAlign = ReadUInt16(audioData, offset + 12);
        var bitsPerSample = ReadUInt16(audioData, offset + 14);

        if (format != 1)
        {
            throw new PronunciationAudioFormatException(
                $"Unsupported WAV encoding {format}. Only PCM format 1 is accepted.");
        }

        if (channels is < 1 or > 8)
        {
            throw new PronunciationAudioFormatException(
                $"Unsupported WAV channel count {channels}. One to eight channels are accepted.");
        }

        if (bitsPerSample != 16)
        {
            throw new PronunciationAudioFormatException(
                $"Unsupported WAV bit depth {bitsPerSample}. Only PCM16 is accepted.");
        }

        if (sampleRate is < 8000 or > 192000)
        {
            throw new PronunciationAudioFormatException(
                $"Unsupported WAV sample rate {sampleRate} Hz.");
        }

        var expectedBlockAlign = channels * sizeof(short);
        var expectedByteRate = sampleRate * expectedBlockAlign;
        if (blockAlign != expectedBlockAlign || byteRate != expectedByteRate)
        {
            throw new PronunciationAudioFormatException(
                "The WAV byte-rate or block-alignment metadata is inconsistent with PCM16 audio.");
        }

        return new WavFormat(channels, (int)sampleRate, blockAlign);
    }

    private static byte[] ConvertToCanonicalPcm(
        byte[] data,
        WavFormat format,
        CancellationToken cancellationToken)
    {
        var sourceFrameCount = data.Length / format.BlockAlign;
        var outputFrameCount = checked((int)Math.Ceiling(sourceFrameCount * (double)DefaultTargetSampleRate / format.SampleRate));
        var pcm = new byte[outputFrameCount * sizeof(short)];

        for (var outputIndex = 0; outputIndex < outputFrameCount; outputIndex++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var sourcePosition = outputIndex * (double)format.SampleRate / DefaultTargetSampleRate;
            var firstFrame = Math.Min((int)sourcePosition, sourceFrameCount - 1);
            var secondFrame = Math.Min(firstFrame + 1, sourceFrameCount - 1);
            var fraction = sourcePosition - firstFrame;
            var first = ReadMixedMonoFrame(data, format, firstFrame);
            var second = ReadMixedMonoFrame(data, format, secondFrame);
            var sample = (short)Math.Round(first + (second - first) * fraction);
            BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(outputIndex * sizeof(short), sizeof(short)), sample);
        }

        return pcm;
    }

    private static double ReadMixedMonoFrame(byte[] data, WavFormat format, int frameIndex)
    {
        var frameOffset = frameIndex * format.BlockAlign;
        var sum = 0d;

        for (var channel = 0; channel < format.Channels; channel++)
        {
            sum += ReadInt16(data, frameOffset + channel * sizeof(short));
        }

        return sum / format.Channels;
    }

    private static double CalculatePeakLevel(byte[] audioData, CancellationToken cancellationToken)
    {
        if (audioData.Length < sizeof(short))
        {
            return 0d;
        }

        var peak = 0d;
        for (var index = 0; index < audioData.Length / sizeof(short); index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            peak = Math.Max(peak, Math.Abs((double)ReadInt16(audioData, index * sizeof(short))));
        }

        return peak / 32768d;
    }

    private static void CopyTo(
        Stream source,
        Stream destination,
        int maximumBytes,
        CancellationToken cancellationToken)
    {
        var buffer = new byte[81920];
        var copiedBytes = 0;
        int bytesRead;

        while ((bytesRead = source.Read(buffer, 0, buffer.Length)) > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            copiedBytes += bytesRead;
            if (copiedBytes > maximumBytes)
            {
                throw new PronunciationAudioFormatException(
                    $"Audio exceeds the {maximumBytes}-byte input limit.");
            }

            destination.Write(buffer, 0, bytesRead);
        }
    }

    private static uint ReadUInt32(byte[] data, int offset)
        => BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset, sizeof(uint)));

    private static ushort ReadUInt16(byte[] data, int offset)
        => BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset, sizeof(ushort)));

    private static short ReadInt16(byte[] data, int offset)
        => BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(offset, sizeof(short)));

    private static bool HasAsciiId(byte[] data, int offset, string expected)
        => data.Length >= offset + 4 && ReadAsciiId(data, offset) == expected;

    private static string ReadAsciiId(byte[] data, int offset)
        => Encoding.ASCII.GetString(data, offset, 4);

    private sealed record WavFormat(int Channels, int SampleRate, int BlockAlign);
}

public sealed record AudioCanonicalizationResult(
    byte[] PcmAudio,
    int Channels,
    int SampleRate,
    int BitsPerSample)
{
    public int SampleCount => PcmAudio.Length / sizeof(short);
    public byte[] ToWav() => AudioPreprocessingService.EncodePcm16Wav(PcmAudio);
}

public sealed record AudioPreprocessingResult(
    byte[] ProcessedAudio,
    int SampleRate,
    double PeakLevel)
{
    public int SampleCount => ProcessedAudio.Length / sizeof(short);
}

public sealed class PronunciationAudioFormatException : IOException
{
    public PronunciationAudioFormatException(string message)
        : base(message)
    {
    }
}
