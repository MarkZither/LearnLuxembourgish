using LearnLuxembourgish.Shared.Models;
using System.Threading;

namespace LearnLuxembourgish.Shared.Services;

public sealed class LocalPronunciationScoringService
{
    private const int MaximumEnvelopeLength = 512;

    public PronunciationScoringResult Score(
        byte[] referenceAudio,
        byte[] learnerAudio,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (referenceAudio is null || learnerAudio is null || referenceAudio.Length == 0 || learnerAudio.Length == 0)
        {
            return Fail(PronunciationScoreBand.VeryLow, "The recording was too quiet or unclear to score. Please try a clearer attempt.");
        }

        using var referenceStream = new MemoryStream(referenceAudio);
        using var learnerStream = new MemoryStream(learnerAudio);

        var audioPreprocessor = new AudioPreprocessingService();
        var referencePrepared = audioPreprocessor.Preprocess(referenceStream, cancellationToken);
        var learnerPrepared = audioPreprocessor.Preprocess(learnerStream, cancellationToken);

        return ScorePrepared(referencePrepared.ProcessedAudio, learnerPrepared.ProcessedAudio, cancellationToken);
    }

    internal PronunciationScoringResult ScorePrepared(
        byte[] referencePcm,
        byte[] learnerPcm,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (referencePcm is null || learnerPcm is null || referencePcm.Length == 0 || learnerPcm.Length == 0)
        {
            return Fail(PronunciationScoreBand.VeryLow, "The recording was too quiet or unclear to score. Please try a clearer attempt.");
        }

        var referenceSamples = ToSampleArray(referencePcm, cancellationToken);
        var learnerSamples = ToSampleArray(learnerPcm, cancellationToken);
        if (referenceSamples.Length == 0 || learnerSamples.Length == 0)
        {
            return Fail(PronunciationScoreBand.VeryLow, "The recording was too quiet or unclear to score. Please try a clearer attempt.");
        }

        var similarity = ComputeWaveformSimilarity(referenceSamples, learnerSamples, cancellationToken);
        var score = Math.Clamp(similarity * 100d, 0d, 100d);
        var band = MapBand(score);

        return new PronunciationScoringResult(
            score,
            true,
            band,
            PronunciationFeedbackCatalog.GetFeedbackText(band));
    }

    public PronunciationScoringResult Score(
        Stream referenceAudio,
        Stream learnerAudio,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(referenceAudio);
        ArgumentNullException.ThrowIfNull(learnerAudio);
        cancellationToken.ThrowIfCancellationRequested();

        using var referenceMemory = new MemoryStream();
        using var learnerMemory = new MemoryStream();

        CopyTo(referenceAudio, referenceMemory, cancellationToken);
        CopyTo(learnerAudio, learnerMemory, cancellationToken);

        return Score(referenceMemory.ToArray(), learnerMemory.ToArray(), cancellationToken);
    }

    private static double ComputeWaveformSimilarity(
        double[] referenceSamples,
        double[] learnerSamples,
        CancellationToken cancellationToken)
    {
        var referenceEnvelope = BuildAmplitudeEnvelope(referenceSamples, cancellationToken);
        var learnerEnvelope = BuildAmplitudeEnvelope(learnerSamples, cancellationToken);

        if (referenceEnvelope.Length == 0 || learnerEnvelope.Length == 0)
        {
            return 0d;
        }

        var targetLength = Math.Min(referenceEnvelope.Length, learnerEnvelope.Length);
        var referenceAligned = ResampleToLength(referenceEnvelope, targetLength, cancellationToken);
        var learnerAligned = ResampleToLength(learnerEnvelope, targetLength, cancellationToken);

        var waveformSimilarity = 0d;
        var maxShift = Math.Max(1, (int)(targetLength * 0.10d));

        for (var shift = -maxShift; shift <= maxShift; shift++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var numerator = 0d;
            var referenceEnergy = 0d;
            var learnerEnergy = 0d;
            var count = 0;

            for (var index = 0; index < targetLength; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();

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

        return Math.Clamp(waveformSimilarity, 0d, 1d);
    }

    private static double[] BuildAmplitudeEnvelope(
        double[] samples,
        CancellationToken cancellationToken)
    {
        if (samples.Length == 0)
        {
            return Array.Empty<double>();
        }

        var envelopeLength = Math.Min(MaximumEnvelopeLength, samples.Length);
        var envelope = new double[envelopeLength];
        var maxValue = 0d;

        for (var envelopeIndex = 0; envelopeIndex < envelopeLength; envelopeIndex++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var start = (long)envelopeIndex * samples.Length / envelopeLength;
            var end = (long)(envelopeIndex + 1) * samples.Length / envelopeLength;
            var sum = 0d;
            var count = 0;

            for (var sampleIndex = (int)start; sampleIndex < end; sampleIndex++)
            {
                sum += Math.Abs(samples[sampleIndex]);
                count++;
            }

            envelope[envelopeIndex] = count == 0 ? 0d : sum / count;
            maxValue = Math.Max(maxValue, envelope[envelopeIndex]);
        }

        if (maxValue <= 0d)
        {
            return envelope;
        }

        for (var index = 0; index < envelope.Length; index++)
        {
            envelope[index] /= maxValue;
        }

        return envelope;
    }

    private static double[] ResampleToLength(
        double[] samples,
        int targetLength,
        CancellationToken cancellationToken)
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
            cancellationToken.ThrowIfCancellationRequested();

            var sourceIndex = (int)Math.Floor(index * (samples.Length / (double)targetLength));
            sourceIndex = Math.Clamp(sourceIndex, 0, samples.Length - 1);
            result[index] = samples[sourceIndex];
        }

        return result;
    }

    private static double[] ToSampleArray(byte[] audioData, CancellationToken cancellationToken)
    {
        if (audioData.Length == 0 || audioData.Length % sizeof(short) != 0)
        {
            return Array.Empty<double>();
        }

        var sampleCount = audioData.Length / sizeof(short);
        var sampleValues = new double[sampleCount];

        for (var index = 0; index < sampleCount; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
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

    private static void CopyTo(Stream source, Stream destination, CancellationToken cancellationToken)
    {
        var buffer = new byte[81920];
        int bytesRead;

        while ((bytesRead = source.Read(buffer, 0, buffer.Length)) > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            destination.Write(buffer, 0, bytesRead);
        }
    }
}

public sealed record PronunciationScoringResult(
    double OverallScore,
    bool IsValid,
    PronunciationScoreBand ScoreBand,
    string Feedback);
