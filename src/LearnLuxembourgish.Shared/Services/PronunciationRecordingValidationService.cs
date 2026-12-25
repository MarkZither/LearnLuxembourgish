using System.Buffers.Binary;
using LearnLuxembourgish.Shared.Models;
using Microsoft.Extensions.Options;

namespace LearnLuxembourgish.Shared.Services;

public sealed class PronunciationRecordingValidationService
{
    private const double SilenceThreshold = 0.05d;
    private const double ClippingThreshold = 0.9d;
    private readonly double _minimumDurationSeconds;
    private readonly double _maximumDurationSeconds;

    public PronunciationRecordingValidationService()
        : this(Options.Create(new PronunciationComparisonOptions()))
    {
    }

    public PronunciationRecordingValidationService(IOptions<PronunciationComparisonOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _minimumDurationSeconds = options.Value.MinRecordingDurationSeconds;
        _maximumDurationSeconds = options.Value.MaxRecordingDurationSeconds;

        if (_minimumDurationSeconds <= 0 || _maximumDurationSeconds < _minimumDurationSeconds)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "The configured recording duration range is invalid.");
        }
    }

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

        try
        {
            var canonical = new AudioPreprocessingService().Canonicalize(recording, cancellationToken);
            return ValidateCanonical(canonical, cancellationToken);
        }
        catch (PronunciationAudioFormatException ex)
        {
            return Invalid("InvalidAudio", ex.Message);
        }
    }

    public PronunciationRecordingValidationResult Validate(
        byte[]? recordingData,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (recordingData is null || recordingData.Length == 0)
        {
            return Invalid("MissingAudio", "No recording was captured. Please try again.");
        }

        try
        {
            var canonical = new AudioPreprocessingService().Canonicalize(recordingData, cancellationToken);
            return ValidateCanonical(canonical, cancellationToken);
        }
        catch (PronunciationAudioFormatException ex)
        {
            return Invalid("InvalidAudio", ex.Message);
        }
    }

    public PronunciationRecordingValidationResult ValidateCanonical(
        AudioCanonicalizationResult canonical,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(canonical);
        cancellationToken.ThrowIfCancellationRequested();

        if (canonical.PcmAudio.Length < sizeof(short))
        {
            return Invalid("TooShort", "Your recording is too short. Please speak the phrase clearly and try again.");
        }

        var durationSeconds = canonical.SampleCount / (double)canonical.SampleRate;
        if (durationSeconds < _minimumDurationSeconds)
        {
            return Invalid("TooShort", "Your recording is too short. Please speak the phrase clearly and try again.");
        }

        if (durationSeconds > _maximumDurationSeconds + 0.05d)
        {
            return Invalid("RecordingTooLong", $"Your recording is longer than {_maximumDurationSeconds:0.#} seconds. Please record a shorter attempt.");
        }

        var peak = 0d;
        var silentSamples = 0;
        var clippedSamples = 0;

        for (var index = 0; index < canonical.SampleCount; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var sample = Math.Abs((double)BinaryPrimitives.ReadInt16LittleEndian(
                canonical.PcmAudio.AsSpan(index * sizeof(short), sizeof(short))) / short.MaxValue);

            peak = Math.Max(peak, sample);
            if (sample < SilenceThreshold)
            {
                silentSamples++;
            }

            if (sample > ClippingThreshold)
            {
                clippedSamples++;
            }
        }

        var silenceRatio = silentSamples / (double)canonical.SampleCount;
        var clippingRatio = clippedSamples / (double)canonical.SampleCount;

        if (peak < 0.04d || silenceRatio >= 0.9d)
        {
            return Invalid("SilentRecording", "We could not detect speech in the recording. Please speak clearly and record again.");
        }

        if (clippingRatio > 0.15d)
        {
            return Invalid("ClippedRecording", "The recording is clipped or too distorted to score. Please try a cleaner take.");
        }

        return new PronunciationRecordingValidationResult(true, null, "Recording quality is ready.");
    }

    private static PronunciationRecordingValidationResult Invalid(string errorCode, string guidanceMessage) =>
        new(false, errorCode, guidanceMessage);
}
