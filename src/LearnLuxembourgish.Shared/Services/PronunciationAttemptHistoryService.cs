using System.Collections.ObjectModel;
using LearnLuxembourgish.Shared.Models;

namespace LearnLuxembourgish.Shared.Services;

public sealed class PronunciationAttemptHistoryService
{
    private readonly List<PronunciationAttemptHistoryEntry> _attempts = [];

    public IReadOnlyList<PronunciationAttemptHistoryEntry> Attempts => new ReadOnlyCollection<PronunciationAttemptHistoryEntry>(_attempts);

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

        var attemptNumber = _attempts.Count(entry => string.Equals(entry.PromptId, promptId, StringComparison.Ordinal)) + 1;
        var attempt = new PronunciationAttemptHistoryEntry(
            AttemptId: $"{promptId}-{attemptNumber}-{Guid.NewGuid():N}",
            PromptId: promptId,
            PromptText: promptText,
            AttemptNumber: attemptNumber,
            RecordedAtUtc: DateTimeOffset.UtcNow,
            Outcome: outcome,
            ReferenceAudioData: referenceAudioData,
            LearnerAudioData: learnerAudioData);

        _attempts.Add(attempt);
        return attempt;
    }

    public PronunciationAttemptHistoryEntry? GetLatestAttempt(string promptId)
    {
        if (string.IsNullOrWhiteSpace(promptId))
        {
            return null;
        }

        return _attempts.LastOrDefault(entry => string.Equals(entry.PromptId, promptId, StringComparison.Ordinal));
    }

    public IReadOnlyList<PronunciationAttemptHistoryEntry> GetAttempts(string promptId)
    {
        if (string.IsNullOrWhiteSpace(promptId))
        {
            return Array.Empty<PronunciationAttemptHistoryEntry>();
        }

        var matches = _attempts
            .Where(entry => string.Equals(entry.PromptId, promptId, StringComparison.Ordinal))
            .ToList();

        return new ReadOnlyCollection<PronunciationAttemptHistoryEntry>(matches);
    }
}
