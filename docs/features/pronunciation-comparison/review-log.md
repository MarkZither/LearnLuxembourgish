# Review: Pronunciation comparison feature

**Date**: 2026-10-17
**Validated artifacts**: [spec.md](spec.md), [tasks.md](tasks.md), [../../architecture/decisions/0006-pronunciation-local-scoring-strategy.md](../../architecture/decisions/0006-pronunciation-local-scoring-strategy.md)
**Reviewed code**: [../../../src/LearnLuxembourgish.Shared/Services/PronunciationComparisonOrchestrator.cs](../../../src/LearnLuxembourgish.Shared/Services/PronunciationComparisonOrchestrator.cs), [../../../src/LearnLuxembourgish.Shared/Services/LocalPronunciationScoringService.cs](../../../src/LearnLuxembourgish.Shared/Services/LocalPronunciationScoringService.cs), [../../../src/LearnLuxembourgish.Shared/Models/PronunciationComparisonModels.cs](../../../src/LearnLuxembourgish.Shared/Models/PronunciationComparisonModels.cs)

## Result

**Status**: PASSED
- Critical: 0
- Major: 0
- Minor: 0

## Checklist

### Spec Compliance

| ID | Requirement | Status | Evidence |
|----|-------------|--------|----------|
| FR-003 | Local comparison returns an overall score for valid attempts | ✅ PASS | [spec.md](spec.md) and [LocalPronunciationScoringService.cs](../../../src/LearnLuxembourgish.Shared/Services/LocalPronunciationScoringService.cs) |
| FR-004 | Learner-friendly feedback is associated with valid score bands | ✅ PASS | [spec.md](spec.md) and [PronunciationComparisonModels.cs](../../../src/LearnLuxembourgish.Shared/Models/PronunciationComparisonModels.cs) |
| FR-005 | Moderate speed, pitch, and volume variation is tolerated | ✅ PASS | [spec.md](spec.md), [0006-pronunciation-local-scoring-strategy.md](../../architecture/decisions/0006-pronunciation-local-scoring-strategy.md), and [LocalPronunciationScoringService.cs](../../../src/LearnLuxembourgish.Shared/Services/LocalPronunciationScoringService.cs) |
| FR-010 | Reference audio is prepared and cached by prompt identity | ✅ PASS | [spec.md](spec.md) and [PronunciationComparisonOrchestrator.cs](../../../src/LearnLuxembourgish.Shared/Services/PronunciationComparisonOrchestrator.cs) |
| FR-011 | Local-only comparison processing is preserved | ✅ PASS | [spec.md](spec.md) and [0006-pronunciation-local-scoring-strategy.md](../../architecture/decisions/0006-pronunciation-local-scoring-strategy.md) |
| FR-015 | D'Sproochmaschinn reference source is the initial phase-one provider | ✅ PASS | [spec.md](spec.md), [tasks.md](tasks.md), and [PronunciationComparisonOrchestrator.cs](../../../src/LearnLuxembourgish.Shared/Services/PronunciationComparisonOrchestrator.cs) |
| FR-016 | Reference sourcing remains behind a provider abstraction | ✅ PASS | [spec.md](spec.md) and [0006-pronunciation-local-scoring-strategy.md](../../architecture/decisions/0006-pronunciation-local-scoring-strategy.md) |

### ADR Compliance

| ADR | Constraint | Status | Evidence |
|-----|-----------|--------|----------|
| ADR-0006 | Local normalized similarity with reference preparation and caching | ✅ PASS | [0006-pronunciation-local-scoring-strategy.md](../../architecture/decisions/0006-pronunciation-local-scoring-strategy.md) and [LocalPronunciationScoringService.cs](../../../src/LearnLuxembourgish.Shared/Services/LocalPronunciationScoringService.cs) |
| ADR-0006 | Same score semantics across clients | ✅ PASS | [0006-pronunciation-local-scoring-strategy.md](../../architecture/decisions/0006-pronunciation-local-scoring-strategy.md) and [PronunciationComparisonModels.cs](../../../src/LearnLuxembourgish.Shared/Models/PronunciationComparisonModels.cs) |

### Build & Tests

| Command | Result |
|---------|--------|
| `dotnet test tests/LearnLuxembourgish.Tests/LearnLuxembourgish.Tests.csproj --filter PronunciationComparisonScoringTests --nologo` | ✅ PASS |

## Findings

### Critical

- None.

### Major

- None.

### Minor

- None.

## Next Steps

- Proceed with the next phase in [tasks.md](tasks.md): invalid recording handling and retry guidance.
- Keep the current local scoring routine and shared result semantics as the contract when implementing Phase 4 and later work.

---

# Follow-up Review: Retry and Replay for Improvement

**Date**: 2026-10-23
**Validated artifacts**: [spec.md](spec.md), [../../architecture/decisions/0006-pronunciation-local-scoring-strategy.md](../../architecture/decisions/0006-pronunciation-local-scoring-strategy.md), [tasks.md](tasks.md)
**Reviewed code**: [../../../src/LearnLuxembourgish.Shared/Models/PronunciationComparisonModels.cs](../../../src/LearnLuxembourgish.Shared/Models/PronunciationComparisonModels.cs), [../../../src/LearnLuxembourgish.Shared/Services/PronunciationAttemptHistoryService.cs](../../../src/LearnLuxembourgish.Shared/Services/PronunciationAttemptHistoryService.cs), [../../../src/LearnLuxembourgish.Shared/Services/PronunciationReplayService.cs](../../../src/LearnLuxembourgish.Shared/Services/PronunciationReplayService.cs), [../../../src/LearnLuxembourgish.Shared/Components/Pages/PronunciationComparison.razor](../../../src/LearnLuxembourgish.Shared/Components/Pages/PronunciationComparison.razor)

## Result

**Status**: PASSED
- Critical: 0
- Major: 0
- Minor: 0

## Checklist

### Spec Compliance

| ID | Requirement | Status | Evidence |
|----|-------------|--------|----------|
| FR-002 | The learner can replay reference audio and the attempt audio in-session. | ✅ PASS | [spec.md](spec.md) and [PronunciationComparison.razor](../../../src/LearnLuxembourgish.Shared/Components/Pages/PronunciationComparison.razor) |
| FR-008 | The feature supports repeated attempts in one session without reloading the exercise context. | ✅ PASS | [spec.md](spec.md) and [PronunciationAttemptHistoryService.cs](../../../src/LearnLuxembourgish.Shared/Services/PronunciationAttemptHistoryService.cs) |
| CC-001 / CC-002 | A valid attempt can be re-recorded and a new result appears as a separate outcome. | ✅ PASS | [spec.md](spec.md) and [PronunciationComparison.razor](../../../src/LearnLuxembourgish.Shared/Components/Pages/PronunciationComparison.razor) |
| FR-009 | The experience remains interactive and responsive while allowing retries. | ✅ PASS | [spec.md](spec.md) and [PronunciationReplayService.cs](../../../src/LearnLuxembourgish.Shared/Services/PronunciationReplayService.cs) |

### ADR Compliance

| ADR | Constraint | Status | Evidence |
|-----|-----------|--------|----------|
| ADR-0006 | Local-first, client-local processing remains the contract and result semantics stay shared. | ✅ PASS | [0006-pronunciation-local-scoring-strategy.md](../../architecture/decisions/0006-pronunciation-local-scoring-strategy.md) |
| ADR-0006 | Retry and invalid-recording guidance stay advisory and do not imply native equivalence. | ✅ PASS | [0006-pronunciation-local-scoring-strategy.md](../../architecture/decisions/0006-pronunciation-local-scoring-strategy.md) and [PronunciationComparison.razor](../../../src/LearnLuxembourgish.Shared/Components/Pages/PronunciationComparison.razor) |

### Build & Tests

| Command | Result |
|---------|--------|
| `dotnet test tests/LearnLuxembourgish.Tests/LearnLuxembourgish.Tests.csproj --nologo --filter PronunciationComparison` | ✅ PASS |

## Findings

### Critical
- None.

### Major
- None.

### Minor
- None.

## Next Steps

- Proceed with the PR or commit workflow for the retry/replay increment.
- Continue the remaining Phase 7 polish tasks only after this validated retry/replay slice is accepted.
