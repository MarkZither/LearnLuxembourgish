using LearnLuxembourgish.Shared.Models;

namespace LearnLuxembourgish.Shared.Services;

public sealed class PronunciationReplayService
{
    public PronunciationReplaySession CreateReplaySession(
        string promptId,
        byte[]? referenceAudioData,
        byte[]? learnerAudioData,
        int attemptCount)
    {
        var referenceAudioDataUrl = BuildAudioDataUrl(referenceAudioData);
        var learnerAudioDataUrl = BuildAudioDataUrl(learnerAudioData);

        return new PronunciationReplaySession(
            PromptId: promptId,
            ReferenceAudioDataUrl: referenceAudioDataUrl,
            LearnerAudioDataUrl: learnerAudioDataUrl,
            AttemptCount: attemptCount,
            CanReplayReference: !string.IsNullOrWhiteSpace(referenceAudioDataUrl),
            CanReplayAttempt: !string.IsNullOrWhiteSpace(learnerAudioDataUrl));
    }

    public PronunciationReplaySession CreateReplaySession(
        string promptId,
        Stream? referenceAudio,
        Stream? learnerAudio,
        int attemptCount)
    {
        return CreateReplaySession(
            promptId,
            referenceAudio is null ? null : ReadBytes(referenceAudio),
            learnerAudio is null ? null : ReadBytes(learnerAudio),
            attemptCount);
    }

    private static string BuildAudioDataUrl(byte[]? audioData)
    {
        if (audioData is null || audioData.Length == 0)
        {
            return string.Empty;
        }

        var base64 = Convert.ToBase64String(audioData);
        return $"data:audio/wav;base64,{base64}";
    }

    private static byte[] ReadBytes(Stream stream)
    {
        if (!stream.CanSeek)
        {
            using var memory = new MemoryStream();
            stream.CopyTo(memory);
            return memory.ToArray();
        }

        var originalPosition = stream.Position;
        stream.Position = 0;

        try
        {
            using var memory = new MemoryStream();
            stream.CopyTo(memory);
            return memory.ToArray();
        }
        finally
        {
            stream.Position = originalPosition;
        }
    }
}
