using LearnLuxembourgish.Shared.Models;

namespace LearnLuxembourgish.Shared.Services;

public sealed class LocalPronunciationScoringService
{
    public PronunciationScoringResult Score(byte[] referenceAudio, byte[] learnerAudio)
    {
        if (referenceAudio is null || learnerAudio is null || referenceAudio.Length == 0 || learnerAudio.Length == 0)
        {
            return Fail(PronunciationScoreBand.VeryLow, "The recording was too quiet or unclear to score. Please try a clearer attempt.");
        }

        using var referenceStream = new MemoryStream(referenceAudio);
        using var learnerStream = new MemoryStream(learnerAudio);

        var referencePrepared = new AudioPreprocessingService().Preprocess(referenceStream);
        var learnerPrepared = new AudioPreprocessingService().Preprocess(learnerStream);

        var referenceSamples = ToSampleArray(referencePrepared.ProcessedAudio);
        var learnerSamples = ToSampleArray(learnerPrepared.ProcessedAudio);

        if (referenceSamples.Length == 0 || learnerSamples.Length == 0)
        {
            return Fail(PronunciationScoreBand.VeryLow, "The recording was too quiet or unclear to score. Please try a clearer attempt.");
        }

        var similarity = ComputeWaveformSimilarity(referenceSamples, learnerSamples);
        var score = Math.Clamp(similarity * 100d, 0d, 100d);
        var band = MapBand(score);
        var isValid = score >= 35d;

        return new PronunciationScoringResult(
            score,
            isValid,
            band,
            isValid ? PronunciationFeedbackCatalog.GetFeedbackText(band) : "The recording was not strong enough to score. Please try a clearer attempt.");
    }

    public PronunciationScoringResult Score(Stream referenceAudio, Stream learnerAudio)
    {
        ArgumentNullException.ThrowIfNull(referenceAudio);
        ArgumentNullException.ThrowIfNull(learnerAudio);

        using var referenceMemory = new MemoryStream();
        using var learnerMemory = new MemoryStream();

        referenceAudio.CopyTo(referenceMemory);
        learnerAudio.CopyTo(learnerMemory);

        return Score(referenceMemory.ToArray(), learnerMemory.ToArray());
    }

    private static double ComputeWaveformSimilarity(double[] referenceSamples, double[] learnerSamples)
    {
        var referenceEnvelope = BuildAmplitudeEnvelope(referenceSamples);
        var learnerEnvelope = BuildAmplitudeEnvelope(learnerSamples);

        if (referenceEnvelope.Length == 0 || learnerEnvelope.Length == 0)
        {
            return 0d;
        }

        var targetLength = Math.Min(referenceEnvelope.Length, learnerEnvelope.Length);
        var referenceAligned = ResampleToLength(referenceEnvelope, targetLength);
        var learnerAligned = ResampleToLength(learnerEnvelope, targetLength);

        var waveformSimilarity = 0d;
        var maxShift = Math.Max(1, (int)(targetLength * 0.10d));

        for (var shift = -maxShift; shift <= maxShift; shift++)
        {
            var numerator = 0d;
            var referenceEnergy = 0d;
            var learnerEnergy = 0d;
            var count = 0;

            for (var index = 0; index < targetLength; index++)
            {
                var referenceIndex = index + shift;
                if (referenceIndex < 0 || referenceIndex >= targetLength)
                {
                    continue;
                }

                var referenceSample = referenceAligned[referenceIndex];
                var learnerSample = learnerAligned[index];

                numerator += referenceSample * learnerSample;
                referenceEnergy += referenceSample * referenceSample;
                learnerEnergy += learnerSample * learnerSample;
                count++;
            }

            if (count == 0 || referenceEnergy <= 0d || learnerEnergy <= 0d)
            {
                continue;
            }

            var correlation = numerator / Math.Sqrt(referenceEnergy * learnerEnergy);
            waveformSimilarity = Math.Max(waveformSimilarity, Math.Max(0d, correlation));
        }

        var frequencySimilarity = ComputeFrequencySimilarity(referenceSamples, learnerSamples);
        var combinedSimilarity = waveformSimilarity * frequencySimilarity;

        return Math.Clamp(combinedSimilarity, 0d, 1d);
    }

    private static double ComputeFrequencySimilarity(double[] referenceSamples, double[] learnerSamples)
    {
        var referenceFrequency = EstimateDominantFrequency(referenceSamples);
        var learnerFrequency = EstimateDominantFrequency(learnerSamples);

        if (referenceFrequency <= 0d || learnerFrequency <= 0d)
        {
            return 0.5d;
        }

        var delta = Math.Abs(referenceFrequency - learnerFrequency);
        var tolerance = Math.Max(referenceFrequency, learnerFrequency) * 0.75d;
        if (tolerance <= 0d)
        {
            return 1d;
        }

        return Math.Clamp(1d - (delta / tolerance), 0d, 1d);
    }

    private static double EstimateDominantFrequency(double[] samples)
    {
        if (samples.Length < 2)
        {
            return 0d;
        }

        var zeroCrossings = 0;
        var previousSample = samples[0];

        for (var index = 1; index < samples.Length; index++)
        {
            var currentSample = samples[index];
            if ((previousSample >= 0d && currentSample < 0d) || (previousSample < 0d && currentSample >= 0d))
            {
                zeroCrossings++;
            }

            previousSample = currentSample;
        }

        if (zeroCrossings == 0)
        {
            return 0d;
        }

        var durationSeconds = samples.Length / 16000d;
        if (durationSeconds <= 0d)
        {
            return 0d;
        }

        return (zeroCrossings / 2d) / durationSeconds;
    }

    private static double[] BuildAmplitudeEnvelope(double[] samples)
    {
        if (samples.Length == 0)
        {
            return Array.Empty<double>();
        }

        var absoluteValues = new double[samples.Length];
        for (var index = 0; index < samples.Length; index++)
        {
            absoluteValues[index] = Math.Abs(samples[index]);
        }

        var windowSize = Math.Max(1, samples.Length / 128);
        var envelope = new double[samples.Length];

        for (var index = 0; index < samples.Length; index++)
        {
            var start = Math.Max(0, index - windowSize / 2);
            var end = Math.Min(samples.Length, index + (windowSize - windowSize / 2));
            var sum = 0d;
            var length = 0;

            for (var offset = start; offset < end; offset++)
            {
                sum += absoluteValues[offset];
                length++;
            }

            envelope[index] = length == 0 ? 0d : sum / length;
        }

        var maxValue = envelope.Max();
        if (maxValue <= 0d)
        {
            return absoluteValues;
        }

        for (var index = 0; index < envelope.Length; index++)
        {
            envelope[index] /= maxValue;
        }

        return envelope;
    }

    private static double[] ResampleToLength(double[] samples, int targetLength)
    {
        if (samples.Length == targetLength)
        {
            return samples;
        }

        var result = new double[targetLength];
        if (targetLength <= 0)
        {
            return result;
        }

        for (var index = 0; index < targetLength; index++)
        {
            var sourceIndex = (int)Math.Floor(index * (samples.Length / (double)targetLength));
            sourceIndex = Math.Clamp(sourceIndex, 0, samples.Length - 1);
            result[index] = samples[sourceIndex];
        }

        return result;
    }

    private static double[] ToSampleArray(byte[] audioData)
    {
        if (audioData.Length == 0 || audioData.Length % sizeof(short) != 0)
        {
            return Array.Empty<double>();
        }

        var sampleCount = audioData.Length / sizeof(short);
        var sampleValues = new double[sampleCount];

        for (var index = 0; index < sampleCount; index++)
        {
            sampleValues[index] = BitConverter.ToInt16(audioData, index * sizeof(short));
        }

        return sampleValues;
    }

    private static PronunciationScoreBand MapBand(double score)
    {
        if (score >= 80d)
        {
            return PronunciationScoreBand.Strong;
        }

        if (score >= 55d)
        {
            return PronunciationScoreBand.Medium;
        }

        if (score >= 35d)
        {
            return PronunciationScoreBand.Low;
        }

        return PronunciationScoreBand.VeryLow;
    }

    private static PronunciationScoringResult Fail(PronunciationScoreBand band, string feedback)
    {
        return new PronunciationScoringResult(0d, false, band, feedback);
    }
}

public sealed record PronunciationScoringResult(
    double OverallScore,
    bool IsValid,
    PronunciationScoreBand ScoreBand,
    string Feedback);
