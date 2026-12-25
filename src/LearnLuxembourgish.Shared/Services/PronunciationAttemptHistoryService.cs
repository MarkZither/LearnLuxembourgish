using System.Collections.ObjectModel;
using LearnLuxembourgish.Shared.Models;
using Microsoft.Extensions.Options;

namespace LearnLuxembourgish.Shared.Services;

public sealed class PronunciationAttemptHistoryService : IDisposable
{
    private readonly object _gate = new();
    private readonly List<PronunciationAttemptHistoryEntry> _attempts = [];
    private readonly Dictionary<string, int> _nextAttemptNumbers = new(StringComparer.Ordinal);
    private readonly int _maximumAttemptCount;
    private readonly long _maximumAudioBytes;
    private long _audioBytes;

    public PronunciationAttemptHistoryService()
        : this(Options.Create(new PronunciationComparisonOptions()))
    {
    }

    public PronunciationAttemptHistoryService(IOptions<PronunciationComparisonOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _maximumAttemptCount = Math.Max(1, options.Value.MaxAttemptHistoryCount);
        _maximumAudioBytes = Math.Max(1, options.Value.MaxAttemptHistoryBytes);
    }

    public IReadOnlyList<PronunciationAttemptHistoryEntry> Attempts
    {
        get
        {
            lock (_gate)
            {
                return _attempts.ToArray();
            }
        }
    }

    public PronunciationAttemptHistoryEntry RecordAttempt(
        string promptId,
        string promptText,
        PronunciationComparisonOutcome outcome,
        byte[]? referenceAudioData = null,
        byte[]? learnerAudioData = null)
    {
        if (string.IsNullOrWhiteSpace(promptId))
        {
            throw new ArgumentException("A prompt identifier is required for each comparison attempt.", nameof(promptId));
        }

        lock (_gate)
        {
            _nextAttemptNumbers.TryGetValue(promptId, out var previousAttemptNumber);
            var attemptNumber = previousAttemptNumber + 1;
            _nextAttemptNumbers[promptId] = attemptNumber;

            var referenceCopy = CloneAudio(referenceAudioData);
            var learnerCopy = CloneAudio(learnerAudioData);
            var retainedBytes = GetAudioLength(referenceCopy) + GetAudioLength(learnerCopy);
            if (retainedBytes > _maximumAudioBytes)
            {
                ClearAudio(referenceCopy);
                ClearAudio(learnerCopy);
                referenceCopy = null;
                learnerCopy = null;
                retainedBytes = 0;
            }

            var attempt = new PronunciationAttemptHistoryEntry(
                AttemptId: $"{promptId}-{attemptNumber}-{Guid.NewGuid():N}",
                PromptId: promptId,
                PromptText: promptText,
                AttemptNumber: attemptNumber,
                RecordedAtUtc: DateTimeOffset.UtcNow,
                Outcome: outcome,
                ReferenceAudioData: referenceCopy,
                LearnerAudioData: learnerCopy);

            _attempts.Add(attempt);
            _audioBytes += retainedBytes;
            EnforceBounds();
            return attempt;
        }
    }

    public PronunciationAttemptHistoryEntry? GetLatestAttempt(string promptId)
    {
        if (string.IsNullOrWhiteSpace(promptId))
        {
            return null;
        }

        lock (_gate)
        {
            return _attempts.LastOrDefault(entry => string.Equals(entry.PromptId, promptId, StringComparison.Ordinal));
        }
    }

    public IReadOnlyList<PronunciationAttemptHistoryEntry> GetAttempts(string promptId)
    {
        if (string.IsNullOrWhiteSpace(promptId))
        {
            return Array.Empty<PronunciationAttemptHistoryEntry>();
        }

        lock (_gate)
        {
            return _attempts
                .Where(entry => string.Equals(entry.PromptId, promptId, StringComparison.Ordinal))
                .ToArray();
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            ClearAllAttempts();
            _nextAttemptNumbers.Clear();
        }
    }

    public void Dispose() => Clear();

    private void EnforceBounds()
    {
        while (_attempts.Count > _maximumAttemptCount || _audioBytes > _maximumAudioBytes)
        {
            var removed = _attempts[0];
            _attempts.RemoveAt(0);
            _audioBytes -= GetAudioLength(removed.ReferenceAudioData);
            _audioBytes -= GetAudioLength(removed.LearnerAudioData);
            ClearAudio(removed.ReferenceAudioData);
            ClearAudio(removed.LearnerAudioData);
        }
    }

    private void ClearAllAttempts()
    {
        foreach (var attempt in _attempts)
        {
            ClearAudio(attempt.ReferenceAudioData);
            ClearAudio(attempt.LearnerAudioData);
        }

        _attempts.Clear();
        _audioBytes = 0;
    }

    private static byte[]? CloneAudio(byte[]? audio)
        => audio is { Length: > 0 } ? audio.ToArray() : null;

    private static long GetAudioLength(byte[]? audio)
        => audio?.LongLength ?? 0;

    private static void ClearAudio(byte[]? audio)
    {
        if (audio is not null)
        {
            Array.Clear(audio);
        }
    }
}
