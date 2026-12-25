using LearnLuxembourgish.Shared.Models;

namespace LearnLuxembourgish.Shared.Services;

public sealed class PronunciationComparisonService : IPronunciationComparisonService
{
    private readonly PronunciationComparisonOrchestrator _orchestrator;

    public PronunciationComparisonService(PronunciationComparisonOrchestrator orchestrator)
    {
        _orchestrator = orchestrator;
    }

    public Task<PronunciationComparisonOutcome> CompareAsync(
        PronunciationComparisonRequest request,
        CancellationToken cancellationToken = default)
    {
        return _orchestrator.CompareAsync(request, cancellationToken);
    }
}
