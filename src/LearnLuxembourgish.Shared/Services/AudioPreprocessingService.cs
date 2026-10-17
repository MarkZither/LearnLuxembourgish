using System.Text;

namespace LearnLuxembourgish.Shared.Services;

public sealed class AudioPreprocessingService
{
    public const int DefaultTargetSampleRate = 16000;

    public AudioPreprocessingResult Preprocess(Stream audioStream, CancellationToken cancellationToken = default)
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
        audioStream.CopyTo(memoryStream);

        var pcmAudio = ExtractPcmData(memoryStream.ToArray());
        var trimmedAudio = TrimSilence(pcmAudio);
        var normalizedAudio = NormalizeAmplitude(trimmedAudio);

        return new AudioPreprocessingResult(
            normalizedAudio,
            DefaultTargetSampleRate,
            CalculatePeakLevel(normalizedAudio));
    }

    public static byte[] ExtractPcmData(byte[] audioData)
    {
        if (audioData.Length < 12)
        {
            return audioData;
        }

        if (audioData[0] == 'R' && audioData[1] == 'I' && audioData[2] == 'F' && audioData[3] == 'F')
        {
            var dataOffset = 12;
            while (dataOffset + 8 <= audioData.Length)
            {
                var chunkId = Encoding.ASCII.GetString(audioData, dataOffset, 4);
                var chunkSize = BitConverter.ToInt32(audioData, dataOffset + 4);

                if (chunkId == "data")
                {
                    var payloadLength = Math.Min(chunkSize, audioData.Length - (dataOffset + 8));
                    var payload = new byte[payloadLength];
                    Array.Copy(audioData, dataOffset + 8, payload, 0, payloadLength);
                    return payload;
                }

                dataOffset += 8 + chunkSize;
            }
        }

        return audioData;
    }

    public static byte[] TrimSilence(byte[] audioData)
    {
        if (audioData.Length < 2)
        {
            return audioData;
        }

        var sampleCount = audioData.Length / sizeof(short);
        var startIndex = 0;
        var endIndex = audioData.Length;

        for (var index = 0; index < sampleCount; index++)
        {
            var sample = BitConverter.ToInt16(audioData, index * sizeof(short));
            if (Math.Abs((double)sample) > 32)
            {
                startIndex = index * sizeof(short);
                break;
            }
        }

        for (var index = sampleCount - 1; index >= 0; index--)
        {
            var sample = BitConverter.ToInt16(audioData, index * sizeof(short));
            if (Math.Abs((double)sample) > 32)
            {
                endIndex = (index + 1) * sizeof(short);
                break;
            }
        }

        if (startIndex >= endIndex)
        {
            return Array.Empty<byte>();
        }

        var trimmed = new byte[endIndex - startIndex];
        Array.Copy(audioData, startIndex, trimmed, 0, trimmed.Length);
        return trimmed;
    }

    public static byte[] NormalizeAmplitude(byte[] audioData)
    {
        if (audioData.Length < sizeof(short))
        {
            return audioData;
        }

        var sampleCount = audioData.Length / sizeof(short);
        var peak = 0d;

        for (var index = 0; index < sampleCount; index++)
        {
            var sample = BitConverter.ToInt16(audioData, index * sizeof(short));
            peak = Math.Max(peak, Math.Abs((double)sample));
        }

        if (peak <= 0d || peak >= 30000d)
        {
            return audioData;
        }

        var scale = 22000d / peak;
        var normalized = new byte[audioData.Length];

        for (var index = 0; index < sampleCount; index++)
        {
            var sample = BitConverter.ToInt16(audioData, index * sizeof(short));
            var adjusted = (short)Math.Clamp(sample * scale, short.MinValue, short.MaxValue);
            BitConverter.GetBytes(adjusted).CopyTo(normalized, index * sizeof(short));
        }

        return normalized;
    }

    private static double CalculatePeakLevel(byte[] audioData)
    {
        if (audioData.Length < sizeof(short))
        {
            return 0d;
        }

        var peak = 0d;
        var sampleCount = audioData.Length / sizeof(short);

        for (var index = 0; index < sampleCount; index++)
        {
            var sample = BitConverter.ToInt16(audioData, index * sizeof(short));
            peak = Math.Max(peak, Math.Abs((double)sample));
        }

        return peak / 32768d;
    }
}

public sealed record AudioPreprocessingResult(
    byte[] ProcessedAudio,
    int SampleRate,
    double PeakLevel)
{
    public int SampleCount => ProcessedAudio.Length / sizeof(short);
}
