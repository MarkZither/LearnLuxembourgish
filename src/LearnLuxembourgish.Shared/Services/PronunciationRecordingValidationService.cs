using LearnLuxembourgish.Shared.Models;

namespace LearnLuxembourgish.Shared.Services;

public sealed class PronunciationRecordingValidationService
{
    private const double MinimumDurationSeconds = 0.35d;
    private const double MinimumUsableSeconds = 0.6d;
    private const double SilenceThreshold = 0.05d;
    private const double ClippingThreshold = 0.9d;

    public PronunciationRecordingValidationResult Validate(
        Stream? recording,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (recording is null)
        {
            return Invalid("MissingAudio", "No recording was captured. Please try again.");
        }

        if (!recording.CanRead)
        {
            return Invalid("InvalidAudio", "The recording could not be read. Please record again.");
        }

        using var memoryStream = new MemoryStream();
        if (recording.CanSeek)
        {
            var originalPosition = recording.Position;
            recording.Position = 0;

            try
            {
                recording.CopyTo(memoryStream);
            }
            finally
            {
                recording.Position = originalPosition;
            }
        }
        else
        {
            recording.CopyTo(memoryStream);
        }

        return Validate(memoryStream.ToArray());
    }

    public PronunciationRecordingValidationResult Validate(byte[]? recordingData)
    {
        if (recordingData is null || recordingData.Length == 0)
        {
            return Invalid("MissingAudio", "No recording was captured. Please try again.");
        }

        if (recordingData.Length < 2)
        {
            return Invalid("TooShort", "Your recording is too short. Please speak the phrase clearly and try again.");
        }

        var samples = ToNormalizedSamples(recordingData);
        if (samples.Length == 0)
        {
            return Invalid("InvalidAudio", "The recording could not be read. Please record again.");
        }

        var durationSeconds = samples.Length / 16000d;
        if (durationSeconds < MinimumDurationSeconds)
        {
            return Invalid("TooShort", "Your recording is too short. Please speak the phrase clearly and try again.");
        }

        var peak = samples.Max();
        var silenceRatio = samples.Count(sample => sample < SilenceThreshold) / (double)samples.Length;
        var clippingRatio = samples.Count(sample => sample > ClippingThreshold) / (double)samples.Length;

        if (peak < 0.04d || silenceRatio >= 0.9d)
        {
            return Invalid("SilentRecording", "We could not detect speech in the recording. Please speak clearly and record again.");
        }

        if (durationSeconds < MinimumUsableSeconds && silenceRatio > 0.5d)
        {
            return Invalid("TooShort", "Your recording is too short or too quiet. Please speak the phrase clearly and try again.");
        }

        if (clippingRatio > 0.15d)
        {
            return Invalid("ClippedRecording", "The recording is clipped or too distorted to score. Please try a cleaner take.");
        }

        return new PronunciationRecordingValidationResult(true, null, "Recording quality is ready.");
    }

    private static double[] ToNormalizedSamples(byte[] recordingData)
    {
        if (recordingData.Length % sizeof(short) != 0)
        {
            var trimmedLength = recordingData.Length - (recordingData.Length % sizeof(short));
            if (trimmedLength <= 0)
            {
                return Array.Empty<double>();
            }

            recordingData = recordingData[..trimmedLength];
        }

        var sampleCount = recordingData.Length / sizeof(short);
        var samples = new double[sampleCount];

        for (var index = 0; index < sampleCount; index++)
        {
            var offset = index * sizeof(short);
            var value = BitConverter.ToInt16(recordingData, offset);
            samples[index] = Math.Abs((double)value / short.MaxValue);
        }

        return samples;
    }

    private static PronunciationRecordingValidationResult Invalid(string errorCode, string guidanceMessage)
        => new(false, errorCode, guidanceMessage);
}
