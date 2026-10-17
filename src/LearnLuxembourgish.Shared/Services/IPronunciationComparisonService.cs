using LearnLuxembourgish.Shared.Models;

namespace LearnLuxembourgish.Shared.Services;

public interface IPronunciationComparisonService
{
    Task<PronunciationComparisonOutcome> CompareAsync(
        PronunciationComparisonRequest request,
        CancellationToken cancellationToken = default);
}
