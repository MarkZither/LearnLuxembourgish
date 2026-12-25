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

---

# Pre-Completion Review: Phases 4–7 and Outstanding UI Tasks

**Date**: 2026-12-24
**Validated artifacts**: [spec.md](spec.md), [tasks.md](tasks.md), [../../architecture/decisions/0006-pronunciation-local-scoring-strategy.md](../../architecture/decisions/0006-pronunciation-local-scoring-strategy.md)
**Reviewed code**: [../../../src/LearnLuxembourgish.Shared/Components/Pages/PronunciationComparison.razor](../../../src/LearnLuxembourgish.Shared/Components/Pages/PronunciationComparison.razor), [../../../src/LearnLuxembourgish.Shared/Services/PronunciationComparisonOrchestrator.cs](../../../src/LearnLuxembourgish.Shared/Services/PronunciationComparisonOrchestrator.cs), [../../../src/LearnLuxembourgish.Shared/Services/PronunciationRecordingValidationService.cs](../../../src/LearnLuxembourgish.Shared/Services/PronunciationRecordingValidationService.cs), [../../../src/LearnLuxembourgish.Shared/Services/MicrophonePermissionGuidanceService.cs](../../../src/LearnLuxembourgish.Shared/Services/MicrophonePermissionGuidanceService.cs), [../../../src/LearnLuxembourgish.Shared/Services/PronunciationSemanticPolicyService.cs](../../../src/LearnLuxembourgish.Shared/Services/PronunciationSemanticPolicyService.cs), [../../../src/LearnLuxembourgish.Shared/Services/PronunciationAttemptHistoryService.cs](../../../src/LearnLuxembourgish.Shared/Services/PronunciationAttemptHistoryService.cs), [../../../src/LearnLuxembourgish.Shared/Services/PronunciationReplayService.cs](../../../src/LearnLuxembourgish.Shared/Services/PronunciationReplayService.cs), [../../../src/LearnLuxembourgish.Mobile/Components/Pages/PronunciationComparisonPage.razor](../../../src/LearnLuxembourgish.Mobile/Components/Pages/PronunciationComparisonPage.razor), [../../../src/LearnLuxembourgish.Web/Components/Pages/PronunciationComparisonPage.razor](../../../src/LearnLuxembourgish.Web/Components/Pages/PronunciationComparisonPage.razor), [../../../tests/LearnLuxembourgish.Tests/PronunciationComparisonScoringTests.cs](../../../tests/LearnLuxembourgish.Tests/PronunciationComparisonScoringTests.cs)

## Result

**Status**: PASSED_WITH_FINDINGS
- Critical: 0
- Major: 2
- Minor: 3

## Checklist

### Service Readiness for Unchecked Phase 4 UI Tasks

| Service | Status | Notes |
|---------|--------|-------|
| `PronunciationRecordingValidationService` | ✅ Ready | Silence, duration, and clipping detection all correct. Tested. |
| `MicrophonePermissionGuidanceService` | ✅ Ready | Guidance messages for Denied/Unavailable/default states correct. Untested (see F-004). |
| Orchestrator validation guardrails | ✅ Ready | Blocks scoring before validation, logs permission failures separately. `IsPermissionFailure` correctly maps `PermissionDenied`, `MicrophoneUnavailable`, and `MissingAudio`. |
| `IRecordingCaptureService` DI registration | ✅ Ready | Registered in both `MauiProgram.cs` and `Program.cs` via platform-specific adapters. |
| `IRecordingCaptureService` injection in shared UI | ❌ Missing | **Not injected into `PronunciationComparison.razor`** — blocks all Phase 4 UI work (see F-001). |
| `IMicrophonePermissionService` injection in shared UI | ❌ Missing | Not injected in shared component or either route host page — blocks FR-014 (see F-002). |

### Spec Compliance

| ID | Requirement | Status | Evidence |
|----|-------------|--------|----------|
| FR-001 | Learner can record a pronunciation attempt in Mobile and Web | ❌ FAIL | `ToggleRecording()` in [PronunciationComparison.razor](../../../src/LearnLuxembourgish.Shared/Components/Pages/PronunciationComparison.razor) stubs audio with `CreateReferenceTone` instead of calling `IRecordingCaptureService` |
| FR-006 | Unusable attempts are rejected with invalid recording feedback | ⚠️ PARTIAL | Service layer correct; unreachable from real user action because recording is stubbed |
| FR-007 | No normal score displayed for invalid attempts | ✅ PASS | `ShouldRenderScore` check in [PronunciationComparison.razor](../../../src/LearnLuxembourgish.Shared/Components/Pages/PronunciationComparison.razor) correctly suppresses score block |
| FR-008 | Repeatable retry flow for multiple attempts in one session | ✅ PASS | [PronunciationAttemptHistoryService.cs](../../../src/LearnLuxembourgish.Shared/Services/PronunciationAttemptHistoryService.cs) and UI reset path correct |
| FR-009 | UI remains responsive; cancellation allowed before completion | ⚠️ PARTIAL | Cancel button calls `ResetState()` but no `CancellationToken` passed to `CompareAsync`; async task continues after UI reset (see F-003) |
| FR-012 | No phoneme-level or native-equivalence claims in feedback | ✅ PASS | `PronunciationFeedbackCatalog` wording and semantic policy wording are advisory only |
| FR-013 | Equivalent result semantics across Mobile and Web | ✅ PASS | `PronunciationSemanticPolicyService` enforced in orchestrator; both clients share one classification path |
| FR-014 | Microphone access guidance shown when recording cannot start | ❌ FAIL | `IMicrophonePermissionService` not injected in shared component or route host pages; `MicrophonePermissionGuidanceService` exists but is never invoked from the UI |
| CC-003 | Silent recording produces no score, shows retry guidance | ⚠️ PARTIAL | Service correctly produces `SilentRecording` outcome; UI cannot trigger this from real microphone input |
| CC-005 | Feedback contains no phoneme precision or native-equivalence claims | ✅ PASS | Semantic policy and feedback catalog wording verified |
| CC-006 | Matching validity classification and feedback band across clients | ✅ PASS | Shared semantic policy service, single classification path in orchestrator |

### Conformance Test Mapping

| CC-ID | Scenario | Test Case | Status |
|-------|----------|-----------|--------|
| CC-003 | Silent recording → invalid, no score | `PronunciationRecordingValidationService_RejectsSilentRecording` | ✅ Mapped (service level) |
| CC-003 | Short recording → invalid, no score | `PronunciationComparisonOrchestrator_RejectsShortRecordingBeforeScoring` | ✅ Mapped (orchestrator level) |
| CC-005 | No phoneme precision claims in feedback | No dedicated test | ⚠️ Not mapped |
| CC-006 | Cross-client semantic consistency | `PronunciationSemanticPolicyService_UsesConsistentCrossClientSemantics` | ✅ Mapped |

### ADR Compliance

| ADR | Constraint | Status | Evidence |
|-----|-----------|--------|----------|
| ADR-0006 | All scoring remains local in the active client | ✅ PASS | Orchestrator and scoring service are both in-process; no network calls during comparison |
| ADR-0006 | Invalid recordings never produce a normal score | ✅ PASS | Orchestrator validation guardrail verified; `ShouldRenderScore` enforced in UI |
| ADR-0006 | Feedback is advisory and non-certifying | ✅ PASS | Semantic policy wording verified |
| ADR-0006 | Reference provider remains behind `IReferenceAudioSourceService` | ✅ PASS | D'Sproochmaschinn adapter isolated; orchestrator uses abstraction |
| ADR-0006 | Cross-client semantic parity via shared classification path | ✅ PASS | `PronunciationSemanticPolicyService` enforced in orchestrator; both clients use it |

### Codebase Consistency

| Aspect | Status | Observation |
|--------|--------|-------------|
| Service naming | ✅ | Consistent with existing project conventions |
| DI registration | ✅ | All new services registered in both `MauiProgram.cs` and `Program.cs` |
| Record types for models | ✅ | `PronunciationAttemptHistoryEntry`, `PronunciationReplaySession`, `NormalizedPronunciationComparisonInput` follow record patterns |
| Constructor overloads in orchestrator | ⚠️ Minor | Three public constructors for partial injection — acceptable but adds surface area; no breaking change |

### Build and Tests

| Command | Result |
|---------|--------|
| `dotnet test tests/LearnLuxembourgish.Tests/LearnLuxembourgish.Tests.csproj --nologo` | ✅ PASS — 60 passed, 0 failed |
| Pronunciation-specific tests | ✅ 7 pronunciation tests all pass |

## Findings

### Critical

- **F-001: A usable noisy recording can be invalidated by a brittle similarity feature.**
  - Expected: After recording-quality validation passes, the learner receives a score and advisory feedback. Recording validity should not depend on a 35-point pronunciation-similarity cutoff.
  - Found: Whole-file zero-crossing frequency is estimated across all samples, including low-energy pauses, at [LocalPronunciationScoringService.cs](../../../src/LearnLuxembourgish.Shared/Services/LocalPronunciationScoringService.cs:174). It is compared using a tolerance tied to the larger estimated frequency at line 158, then multiplied with envelope correlation at line 139. Any score below 35 becomes `IsValid = false` at line 54. The orchestrator maps that state to `InsufficientAudio` at [PronunciationComparisonOrchestrator.cs](../../../src/LearnLuxembourgish.Shared/Services/PronunciationComparisonOrchestrator.cs:191).
  - Evidence: A diagnostic speech-like model with the same intermittent energy and only low-level background noise produced an envelope correlation around 0.78, but zero-crossing similarity became zero. The final score was therefore zero and the outcome was a retry. This simulation does not replace real speech fixtures, but it demonstrates the exact noise failure mechanism in the implementation.
  - Minimal change: Keep recording-quality validity separate from the similarity score. Do not multiply one global zero-crossing estimate into the score. At minimum, calculate features only over detected speech frames and remove the multiplier until frame-level features are calibrated against representative speech.

### Major

- **F-002: The score bands are not calibrated or required by the spec.**
  - Expected: The 35, 55, and 80 boundaries are supported by measured conformance data, or low scores remain valid with developing feedback.
  - Found: The fixed thresholds at [LocalPronunciationScoringService.cs](../../../src/LearnLuxembourgish.Shared/Services/LocalPronunciationScoringService.cs:298) are not stated in the spec or ADR. A 35-point threshold directly creates the retry category.
  - Suggested fix: Preserve `IsValid` from recording validation. Map every numeric score to a feedback band, and establish retry-only conditions from recording quality. Calibrate band boundaries later with representative recordings.

- **F-003: Reference media format is discarded before preprocessing.**
  - Expected: A reference marked as MP3, OGG, WebM, or another compressed format is decoded before PCM scoring, or is rejected with a format-specific diagnostic.
  - Found: D'Sproochmaschinn returns bytes and a content type, but preparation retains only bytes at [ReferenceAudioPreparationService.cs](../../../src/LearnLuxembourgish.Shared/Services/ReferenceAudioPreparationService.cs:59). `AudioPreprocessingService` returns non-WAV bytes unchanged at [AudioPreprocessingService.cs](../../../src/LearnLuxembourgish.Shared/Services/AudioPreprocessingService.cs:81). Replay also labels every reference `audio/wav` at [PronunciationReplayService.cs](../../../src/LearnLuxembourgish.Shared/Services/PronunciationReplayService.cs:46).
  - Suggested fix: Decode references into canonical mono 16 kHz PCM16 WAV before caching, and store the resulting format metadata. Reject unsupported formats explicitly.

- **F-004: WAV metadata is not validated and sample rates are not aligned.**
  - Expected: Both inputs are verified as PCM16 mono and resampled to 16 kHz, or incompatible formats are rejected.
  - Found: The parser extracts `data` without reading `fmt ` at [AudioPreprocessingService.cs](../../../src/LearnLuxembourgish.Shared/Services/AudioPreprocessingService.cs:47), and the result reports 16 kHz unconditionally at line 31. The scorer assumes 16 kHz at [LocalPronunciationScoringService.cs](../../../src/LearnLuxembourgish.Shared/Services/LocalPronunciationScoringService.cs:197).
  - Suggested fix: Parse PCM format, channel count, bit depth, and sample rate. Resample valid PCM to 16 kHz and mix channels to mono, or reject anything outside the canonical contract before validation.

- **F-005: The preprocessor and scorer repeat the same preparation.**
  - Expected: Canonical PCM preprocessing occurs once at one contract boundary.
  - Found: The orchestrator preprocesses both inputs at [PronunciationComparisonOrchestrator.cs](../../../src/LearnLuxembourgish.Shared/Services/PronunciationComparisonOrchestrator.cs:182), then calls `Score(...)`, which preprocesses both again at [LocalPronunciationScoringService.cs](../../../src/LearnLuxembourgish.Shared/Services/LocalPronunciationScoringService.cs:25). `ScorePrepared(...)` already exists.
  - Impact: The result boundary is ambiguous and unnecessary work is performed. The current normalization is approximately idempotent, so this is not the primary reason for the observed retry, but it should be removed to keep diagnostics deterministic.
  - Suggested fix: Have the orchestrator call `ScorePrepared(...)` after preprocessing and reserve `Score(...)` for raw byte callers.

- **F-006: Tests validate synthetic tones rather than pronunciation behavior.**
  - Expected: Tests cover real or representative speech recordings with pauses, harmonics, speed changes, pitch variation, and ordinary noise.
  - Found: Scoring coverage uses generated sine waves in [PronunciationComparisonScoringTests.cs](../../../tests/LearnLuxembourgish.Tests/PronunciationComparisonScoringTests.cs:11), including the performance test at line 204. Browser tests mock a five-byte stream in [WebRecordingCaptureServiceTests.cs](../../../tests/LearnLuxembourgish.Tests/WebRecordingCaptureServiceTests.cs:14).
  - Suggested fix: Add checked-in representative PCM fixtures or a deterministic speech-like fixture generator. Cover clean speech, light noise during pauses, moderate pace and pitch changes, clipping, compressed references, and exact band boundaries.

- **F-007: Learner Web audio is scored on the Web server rather than locally in the browser.**
  - Expected: Phase-one comparison remains local in the active client and learner speech is not uploaded by default.
  - Found: Interactive Server copies the recording through `WebRecordingCaptureService` and stores it in a singleton attempt history registered at [Program.cs](../../../src/LearnLuxembourgish.Web/Program.cs:52). The core `PronunciationComparisonService` runs server-side shared logic.
  - Impact: This contradicts the local-first boundary and creates cross-user retention risk before the algorithm is calibrated.
  - Suggested fix: Move scoring and transient replay to the browser client, or revise the spec and ADR explicitly before retaining server-side processing. Make history circuit-scoped and bounded if server-side processing remains.

### Minor

- **F-008: The UI masks the source of an invalid outcome.**
  - File: [PronunciationComparison.razor](../../../src/LearnLuxembourgish.Shared/Components/Pages/PronunciationComparison.razor:355)
  - The status alert uses the same message for validation failure, low score, reference failure, and scoring exception. The detailed `Feedback` and `GuidanceMessage` remain in the result card, but the specific `ErrorCode` is not displayed. Show a concise code or category and distinct guidance for `SilentRecording`, `TooShort`, `ClippedRecording`, `InsufficientAudio`, and `DeviceResourceFailure`.

- **F-009: The silence and duration configuration is internally inconsistent.**
  - File: [PronunciationRecordingValidationService.cs](../../../src/LearnLuxembourgish.Shared/Services/PronunciationRecordingValidationService.cs:7)
  - The validator hard-codes 0.35 and 0.6 seconds and has no maximum, while `PronunciationComparisonOptions` defines 0.75 and 12 seconds. Inject the options or remove unused configuration so the contract is unambiguous.

## Minimal Completion Sequence

1. Resolve F-001 and F-002 so valid but imperfect attempts always receive a numeric score and cannot be mislabeled as bad capture.
2. Resolve F-003 and F-004 so D'Sproochmaschinn output and WAV metadata are handled explicitly rather than interpreted as raw PCM by default.
3. Remove double preprocessing in F-005 and retain distinct error categories in F-008.
4. Add representative speech and noisy-audio regression fixtures from F-006. Use their measured score distributions to calibrate band thresholds.
5. Resolve or explicitly revise the server-side local-first architecture in F-007 before completion.

## Learning Insights

- **A feature can be valid for synthetic tones and invalid for speech.** Global envelope and zero-crossing metrics are easy to verify with tones, but real speech is intermittent, harmonic, and noise-bearing. A test matrix should reflect those production properties before a similarity metric is treated as a product signal.
- **Recording validity and similarity quality are different decisions.** Validation asks whether the input can be processed safely. Similarity asks how closely it matches a reference. Combining both through the same 35-point cutoff hides the cause of failure and encourages learners to re-record instead of improving their attempt.

## Next Steps

The algorithm must be revised and regression-tested before the feature is marked complete. The next implementation step should preserve the current canonical Web WAV path, separate validation from scoring validity, and replace or gate the global zero-crossing contribution with a noise-aware speech feature pipeline.

---

# Focused Review: Pronunciation Scoring Correction Slice

**Date**: 2026-12-24
**Validated artifacts**: [spec.md](spec.md), [0006-pronunciation-local-scoring-strategy.md](../../architecture/decisions/0006-pronunciation-local-scoring-strategy.md), explicit correction requirements from the review request
**Reviewed code**: `LocalPronunciationScoringService.cs`, `PronunciationComparisonOrchestrator.cs`, `PronunciationSemanticPolicyService.cs`, `PronunciationComparison.razor`, `PronunciationComparisonScoringTests.cs`
**Excluded by review scope**: compressed decoding and browser-local architecture

## Result

**Status**: PASSED
- Critical: 0
- Major: 0
- Minor: 0

## Checklist

| Requirement | Status | Evidence |
|-------------|--------|----------|
| Envelope-only phase-one score | PASS | `LocalPronunciationScoringService.cs:80` returns amplitude-envelope similarity without a zero-crossing multiplier. |
| Normal numeric scores remain valid | PASS | `LocalPronunciationScoringService.cs:51-59` maps the numeric score to a band and returns `IsValid = true`; empty or malformed prepared data remains a failure. |
| Invalid states are reserved for validation, preprocessing, or data failures | PASS | The scorer invalidates only empty or non-scoreable data at `LocalPronunciationScoringService.cs:37-48`. The orchestrator retains validation and operational failure paths. |
| Orchestrator scores after one preprocessing pass | PASS | `PronunciationComparisonOrchestrator.cs:181-188` preprocesses each input once and calls `ScorePrepared`. |
| Low and VeryLow map to Valid and Developing | PASS | `PronunciationSemanticPolicyService.cs:48-61` maps both bands to `Valid`, `Developing`, and score rendering. |
| Ready UI displays a numeric score for low outcomes | PASS | `PronunciationComparison.razor:85-89` renders the score when `ShouldRenderScore` is true, and `:355-358` uses the same semantic flag for the ready status. |
| Noisy processable speech coverage | PASS | `PronunciationComparisonScoringTests.cs:246` verifies a numeric rendered result with no error code. |
| Low score remains valid | PASS | `PronunciationComparisonScoringTests.cs:22-39` and `:297-305` verify valid Low or VeryLow numeric outcomes. |
| Zero-crossing mismatch coverage | PASS | `PronunciationComparisonScoringTests.cs:284` verifies the envelope score is retained when crossing patterns differ. |
| Single preprocessing coverage | PASS | `PronunciationComparisonScoringTests.cs:265` exercises RIFF-like prepared PCM so a second preprocessing pass fails the expected score. |

### Build and Tests

| Command | Result |
|---------|--------|
| Focused `PronunciationComparisonScoringTests` | PASS, 19/19 |
| Full `LearnLuxembourgish.Tests` suite | PASS, 92/92 |
| IDE diagnostics for the five scoped files | PASS, no errors |

## Findings

No findings in the completed correction slice.

## Review Notes

- The five specialized review dimensions were checked by the parent reviewer because delegated review workers were unavailable in the current runtime.
- Findings from prior broader reviews outside this correction scope were not re-raised.
- Package vulnerability warnings reported by `dotnet test` are unrelated pre-existing dependency diagnostics and do not affect this slice verdict.

## Next Steps

Proceed with this correction slice. No blocking or non-blocking corrections are required within the reviewed scope.

---

# Final Closure Review: Local Pronunciation Comparison

**Date**: 2026-12-24
**Closure verdict**: NOT_READY
**Validated artifacts**: [spec.md](spec.md), [tasks.md](tasks.md), [ADR-0006](../../architecture/decisions/0006-pronunciation-local-scoring-strategy.md), [PronunciationComparision.md](../../PronunciationComparision.md)
**Reviewed scope**: All current pronunciation comparison changes in Shared, Mobile, Web, AppHost, and tests.
**Review worker status**: The five specialized review workers were unavailable in this runtime. The parent reviewer performed the spec, ADR, code, security, and test checks directly.

## Result

**Status**: FAILED
- Critical: 0
- Major: 6
- Minor: 1

The Web happy path works and the latest build and 92-test suite pass, but the implementation does not yet satisfy the feature's Mobile scope, local-only Web requirement, canonical reference-audio contract, privacy and retention controls, or measurable acceptance evidence. The focused scoring correction is valid, but it is not a feature closure review.

## Checklist

### Spec and ADR Compliance

| ID | Requirement or constraint | Status | Evidence |
|---|---|---|---|
| FR-001 | Real recording in Mobile and Web | PARTIAL | Web uses `MediaRecorder` and returns WAV at [web-recording-capture.js](../../../src/LearnLuxembourgish.Web/wwwroot/js/web-recording-capture.js:24). Mobile still returns synthetic bytes at [MobileRecordingCaptureService.cs](../../../src/LearnLuxembourgish.Mobile/Services/MobileRecordingCaptureService.cs:24). |
| FR-002 | Replay reference and learner audio | PASS | The shared component and replay service expose both playback paths. |
| FR-003 | Comparison runs locally in the active client | FAIL | Interactive Server renders the Web component in a server circuit at [Program.cs](../../../src/LearnLuxembourgish.Web/Program.cs:13), streams captured audio to the server at [WebRecordingCaptureService.cs](../../../src/LearnLuxembourgish.Web/Services/WebRecordingCaptureService.cs:66), and runs the orchestrator as a server singleton. |
| FR-005 | Moderate speaking variation remains valid | PARTIAL | Envelope comparison is bounded and low scores remain valid, but the test evidence is synthetic. |
| FR-006 / CC-003 | Unusable recordings are rejected | PASS AT UNIT LEVEL | Silence, short input, and clipping are covered by the validator and tests. Real media remains unverified beyond the user's Web session. |
| FR-008 | Repeated attempts produce separate outcomes | PASS | History appends separate entries, but Web history lifetime is not user-scoped. |
| FR-009 | Cancellation keeps the UI responsive | PASS | Comparison tokens are canceled, and Cancel stops an active browser recording. |
| FR-010 | Reference audio is prepared and cached by prompt identity | PARTIAL | Prompt text participates in the cache key, but Web cache is process-global and format metadata is discarded. |
| FR-011 | Phase-one comparison remains local | FAIL | Web learner audio is sent over the Interactive Server circuit and scored on the server. |
| FR-013 / CC-006 | Cross-client semantic parity | PARTIAL | Both clients share semantic policy, but there is no executed Mobile recording or shared real-audio conformance dataset. |
| FR-014 | Microphone access guidance | PARTIAL | Web checks and requests permission. Mobile always reports permission granted and returns no real capture. |
| FR-015 / CC-007 | D'Sproochmaschinn is the initial source | PASS | The adapter calls the provider with `PromptText` rather than the stable prompt identifier. |
| FR-016 | Reference provider is replaceable | PASS | Sourcing remains behind `IReferenceAudioSourceService`. |
| SC-001 to SC-007 | Measurable pilot, latency, variation, and cross-client outcomes | NOT VERIFIED | No pilot dataset, physical Android run, real browser fixture set, or cross-client result matrix was found. |

### ADR and DI Lifetime Review

| Component | Current Web lifetime | Assessment |
|---|---|---|
| Recording capture and permission | Scoped | Correct for one Blazor circuit. It isolates the browser session. |
| Comparison, scoring, preprocessing, semantic policy | Singleton | Stateless enough for shared use, but this runs on the Web server rather than in the browser. |
| Reference cache | Singleton | Thread-safe dictionary, but process-global, unbounded, and stores only bytes without content type. |
| Reference preparation and source | Singleton | Server-global external reference access and cache population. |
| Attempt history | Singleton | Not acceptable for Web. It retains learner audio and outcomes across circuits and uses an unsynchronized mutable `List`. |
| Replay service | Singleton | Stateless, but creates base64 data URLs from retained audio. |

### Task and Artifact Consistency

- The completed sample-rate alignment task at [tasks.md](tasks.md:15) is not implemented. `AudioPreprocessingService` always reports 16 kHz at [AudioPreprocessingService.cs](../../../src/LearnLuxembourgish.Shared/Services/AudioPreprocessingService.cs:31) and does not read or resample the WAV sample rate.
- The completed Mobile/Web recording task at [tasks.md](tasks.md:18) is incomplete for Mobile. [MobileRecordingCaptureService.cs](../../../src/LearnLuxembourgish.Mobile/Services/MobileRecordingCaptureService.cs:16) only toggles a Boolean, always grants permission, and returns eight synthetic zero bytes.
- Earlier review findings for zero-crossing rejection, low-score invalidation, double preprocessing, Web recording stubs, permission UI, and cancellation are resolved in the current code.
- The earlier review finding for compressed/reference media handling remains unresolved.
- The earlier review finding for Web server-side scoring and retention remains unresolved.
- The latest focused review is accurately scoped to the scoring correction and explicitly excludes compressed decoding and browser-local architecture. It cannot be treated as a closure verdict.
- ADR-0006 is still `Proposed` at [0006-pronunciation-local-scoring-strategy.md](../../architecture/decisions/0006-pronunciation-local-scoring-strategy.md:3), although tasks present it as a completed blocking decision.
- [PronunciationComparision.md](../../PronunciationComparision.md:49) still claims DTW and includes an unrelated MFCC/NWaves implementation plan, while the current scorer uses a normalized amplitude envelope. The document also does not disclose current Interactive Server transfer and server-side scoring.

## Reference Audio Format Verification

A live D'Sproochmaschinn request for `Moien` returned:

| Property | Observed value |
|---|---|
| Status | completed |
| Reported format | wav |
| Reported content type | audio/wav |
| Byte length | 33,478 |
| Container | RIFF/WAVE |
| Encoding | PCM format 1 |
| Channels | 1 |
| Sample rate | 22,050 Hz |
| Bits per sample | 16 |

The user-observed reference is therefore a real WAV today. The browser can play it, and browser playback is not currently hiding a compressed-media MIME mismatch.

It does hide a normalization mismatch. [ReferenceAudioPreparationService.cs](../../../src/LearnLuxembourgish.Shared/Services/ReferenceAudioPreparationService.cs:59) discards the provider content type, while [AudioPreprocessingService.cs](../../../src/LearnLuxembourgish.Shared/Services/AudioPreprocessingService.cs:31) labels the result as 16 kHz without resampling. If the provider later returns MP3, OGG, or another format, [AudioPreprocessingService.cs](../../../src/LearnLuxembourgish.Shared/Services/AudioPreprocessingService.cs:77) treats those compressed bytes as PCM and [PronunciationReplayService.cs](../../../src/LearnLuxembourgish.Shared/Services/PronunciationReplayService.cs:46) still labels them as WAV.

## Build and Tests

| Command | Result |
|---|---|
| `dotnet build LearnLuxembourgish.slnx --no-restore --nologo` | PASS, 19 warnings |
| `dotnet test tests/LearnLuxembourgish.Tests/LearnLuxembourgish.Tests.csproj --no-restore --nologo` | PASS, 92 passed, 0 failed |
| Live D'Sproochmaschinn request for `Moien` | PASS, audio/wav PCM16 mono at 22,050 Hz |
| `git diff --check` | One whitespace warning for an extra blank line at end of the shared Razor component |
| `dotnet list LearnLuxembourgish.slnx package --vulnerable --include-transitive --no-restore` | Existing High and Critical advisories remain in AppHost and other transitive dependencies. They are release-security concerns, not introduced by this feature diff. |

The 92 tests do not prove pronunciation behavior at closure level. The scoring tests use generated tones and synthetic speech-like envelopes at [PronunciationComparisonScoringTests.cs](../../../tests/LearnLuxembourgish.Tests/PronunciationComparisonScoringTests.cs:10). The Web capture test returns a five-byte mocked stream at [WebRecordingCaptureServiceTests.cs](../../../tests/LearnLuxembourgish.Tests/WebRecordingCaptureServiceTests.cs:11). There are no representative real-speech fixtures, compressed reference fixtures, physical Android capture tests, browser E2E tests, or cross-client score matrices. One successful browser session is useful user validation, but it cannot establish the spec's pilot, latency, speed-variation, or cross-client success criteria.

## Findings

### Major

- **F-010: Web comparison violates the local-only requirement.**
  - Expected: FR-003, FR-011, ADR-0006, and the spec invariant require learner audio and scoring to stay in the active client.
  - Found: Interactive Server sends the canonical WAV stream through JS interop to the Web server, and all comparison services run in the server process. [WebRecordingCaptureService.cs](../../../src/LearnLuxembourgish.Web/Services/WebRecordingCaptureService.cs:66), [Program.cs](../../../src/LearnLuxembourgish.Web/Program.cs:48)
  - Smallest code correction: keep capture, transient replay, and scoring in a browser-executable client boundary, for example Blazor WebAssembly or a browser-side implementation with only the final result crossing SignalR.
  - Smallest documentation alternative: explicitly amend the spec and ADR to approve server-side Web processing and revised privacy wording. This requires explicit product and architecture approval. The amendment alone does not solve the retention issue below.

- **F-011: Mobile recording is still a synthetic stub.**
  - Expected: FR-001, FR-014, CC-001, and the completed platform recording task require real Mobile microphone capture and permission behavior.
  - Found: Mobile starts no recorder, always grants permission, and returns eight zero bytes. [MobileRecordingCaptureService.cs](../../../src/LearnLuxembourgish.Mobile/Services/MobileRecordingCaptureService.cs:16)
  - Impact: A silent/short fake attempt cannot validate the Mobile user story, and the checked task is inaccurate.

- **F-012: Web learner audio is retained process-wide without a bound or ownership boundary.**
  - Expected: Learner attempts are local and in-session, with no default upload retention.
  - Found: `PronunciationAttemptHistoryService` is a Web singleton. It stores raw reference and learner byte arrays in a mutable global list and never removes or bounds entries. [Program.cs](../../../src/LearnLuxembourgish.Web/Program.cs:54), [PronunciationAttemptHistoryService.cs](../../../src/LearnLuxembourgish.Shared/Services/PronunciationAttemptHistoryService.cs:8), [PronunciationAttemptHistoryService.cs](../../../src/LearnLuxembourgish.Shared/Services/PronunciationAttemptHistoryService.cs:35)
  - Impact: Audio from separate Blazor circuits accumulates in server memory, can be retained beyond the learner session, and concurrent access to the unsynchronized list risks races or enumeration failures.
  - Minimum correction: make attempt history scoped to a circuit and remove the raw learner audio after replay is no longer required. If the product remains server-side, define and enforce a short retention period and per-user/per-circuit entry and byte limits.

- **F-013: Reference media is neither canonicalized nor format-verified.**
  - Expected: The completed task promises sample-rate alignment and the review concern requires explicit compressed-decoder handling.
  - Found: The live provider result is 22,050 Hz mono PCM16 WAV, but preprocessing reports 16,000 Hz without reading `fmt ` or resampling. Compressed formats are not decoded, and content type is discarded before cache and replay. [AudioPreprocessingService.cs](../../../src/LearnLuxembourgish.Shared/Services/AudioPreprocessingService.cs:27), [ReferenceAudioPreparationService.cs](../../../src/LearnLuxembourgish.Shared/Services/ReferenceAudioPreparationService.cs:44), [SproochmaschinnService.cs](../../../src/LearnLuxembourgish.Shared/Services/SproochmaschinnService.cs:88)
  - Minimum correction: parse container metadata, reject unsupported encoding or decode it, convert to the stated mono 16 kHz PCM16 contract, retain the actual content type, and add a 22.05 kHz fixture plus compressed-media rejection or decoding tests.

- **F-014: The current suite and one browser session do not establish scoring meaning or closure criteria.**
  - Expected: The spec defines pilot, latency, noisy speech, speed variation, and cross-client criteria, while the score bands are explicitly provisional.
  - Found: Tests prove algorithm mechanics and one synthetic noisy envelope case. They do not calibrate score bands, validate actual pronunciation prompts, compare Mobile and Web outputs, or establish SC-001 through SC-007.
  - Minimum correction: add checked-in or controlled real-speech fixtures covering silence, noise, pace and pitch variation, clipping, wrong phrase, correct phrase, and 22.05 kHz reference. Then run physical Android and supported-browser acceptance, including cross-client band consistency.

- **F-015: Closure artifacts make unsupported claims.**
  - Expected: All checked tasks and the final review log must reflect the implemented behavior and approved architecture.
  - Found: [tasks.md](tasks.md:15) marks sample-rate alignment complete, [tasks.md](tasks.md:18) marks Mobile capture complete, and [PronunciationComparision.md](../../PronunciationComparision.md:49) claims DTW/MFCC behavior that the implementation does not provide. ADR-0006 remains proposed while the implementation commits to its architecture.
  - Minimum correction: implementation and test evidence must be completed, or the scope and architecture must be revised with explicit approval before task and review closure claims are made.

### Minor

- **F-016: The shared Razor diff ends with an extra blank line.**
  - File: [PronunciationComparison.razor](../../../src/LearnLuxembourgish.Shared/Components/Pages/PronunciationComparison.razor:466)
  - Evidence: `git diff --check` reports `new blank line at EOF`.
  - This is non-blocking formatting debt.

## Security and Privacy Assessment

- Learner Web audio crosses from the browser to the server over Interactive Server. This contradicts the product privacy promise even if the connection is encrypted.
- Singleton history retains raw learner audio across users and circuits for the lifetime of the process.
- The recording transfer caps the final server stream at 20 MB, but browser recording duration is not tied to the configured 12-second maximum. The cache and history have no total byte or entry limit.
- `Cancel` now releases active browser recording tracks. Scoped Web capture also disposes the browser session when the component's DI scope ends.
- Current logging records prompt identifiers, error categories, and exception context, but no learner audio bytes or prompt text in the pronunciation orchestrator.
- The 92-test run does not establish protection against long recordings, concurrent circuits, cache exhaustion, or cross-circuit retention.

The score bands and generated-reference quality are acceptable phase-one limitations because the spec already labels them provisional and advisory. They must not be presented as calibrated pronunciation accuracy. They do not excuse the local-only, Mobile capture, retention, or acceptance-evidence blockers.

## Next Steps

The feature cannot be closed yet.

1. Resolve the architecture contradiction for Web. Either move processing and transient history to the browser, or obtain explicit approval to amend the spec and ADR for server-side processing.
2. Make Web history scoped and bounded. Remove retained raw audio when the circuit or playback session ends.
3. Replace the Mobile recording stub with real platform capture, permission behavior, and physical-device validation.
4. Canonicalize and validate D'Sproochmaschinn reference media, including a 22.05 kHz resampling fixture and compressed-media rejection or decoding tests.
5. Add representative real-speech and end-to-end evidence, including physical Android and supported desktop browsers.
6. Reconcile task status, ADR status, and the pronunciation comparison documentation with the approved implementation.

After those blockers are resolved, rerun the full five-dimension review. The expected final verdict can then be READY if the documented criteria are met, or READY_WITH_ACCEPTED_RISKS if provisional score calibration and the generated-reference limitation are explicitly accepted.

---

# Current Closure Review: Pronunciation Comparison

**Date**: 2026-12-25
**Closure verdict**: NOT_READY
**Validated artifacts**: [spec.md](spec.md), [tasks.md](tasks.md), [ADR-0006](../../architecture/decisions/0006-pronunciation-local-scoring-strategy.md), [PronunciationComparision.md](../../PronunciationComparision.md)
**Reviewed scope**: All current pronunciation comparison changes, with focused closure verification of the Windows package capability, task states, automated builds and tests, accepted Interactive Server boundary, and formatting state.
**Review method**: The five specialized review workers were unavailable to this reviewer. The parent reviewer performed the spec, ADR, code consistency, security and privacy, and build and test checks directly.

## Current Result

**Status**: FAILED

- Critical: 0
- Major: 2
- Minor: 1

This section is the current closure decision. Earlier sections in this file remain as audit history and their findings are superseded only where the current evidence below explicitly says they are resolved.

The approved Interactive Server Web architecture, privacy controls, native capture code, audio canonicalization, lifecycle tests, and automated builds are substantially complete. The feature cannot be closed because the packaged Windows build does not declare the microphone device capability, and the task tracker still reports completed closure work as open. Physical microphone acceptance remains an explicit post-build risk after these blockers are corrected.

## Closure Checklist

### Specification and Architecture

| ID or concern | Status | Current evidence |
|---|---|---|
| FR-001 and CC-001 | PASS for implementation, BLOCKED for packaged Windows | Android uses `AudioRecord` at [AndroidAudioCaptureBackend.cs](../../../src/LearnLuxembourgish.Mobile/Platforms/Android/AndroidAudioCaptureBackend.cs:24). Windows uses `MediaCapture` at [WindowsAudioCaptureBackend.cs](../../../src/LearnLuxembourgish.Mobile/Platforms/Windows/WindowsAudioCaptureBackend.cs:24). The Windows package manifest lacks the microphone device capability at [Package.appxmanifest](../../../src/LearnLuxembourgish.Mobile/Platforms/Windows/Package.appxmanifest:50). |
| FR-002 | PASS | The shared page provides reference and learner playback and retry controls at [PronunciationComparison.razor](../../../src/LearnLuxembourgish.Shared/Components/Pages/PronunciationComparison.razor:32). |
| FR-003, FR-011, and CC-002 | PASS | ADR-0006 accepts Web comparison in the Interactive Server process. The shared in-process orchestrator is registered as a Web scope at [Program.cs](../../../src/LearnLuxembourgish.Web/Program.cs:61). |
| FR-006, FR-007, and CC-003 | PASS | Canonicalization and validation reject missing, malformed, silent, short, long, and clipped recordings before scoring. |
| FR-008 and FR-009 | PASS | Retry is independent from the previous result, and stop and cancellation paths release capture resources. |
| FR-014 | PARTIAL | Android declares `RECORD_AUDIO`, and both route hosts expose permission guidance. The packaged Windows manifest omits the required microphone capability. |
| FR-015 and FR-016 | PASS | D'Sproochmaschinn receives prompt text behind `IReferenceAudioSourceService`; learner audio is not passed to the provider. |
| FR-017, FR-018, and CC-009 | PASS | Mutable Web history, replay, orchestration, capture, comparison, and permission state are scoped at [Program.cs](../../../src/LearnLuxembourgish.Web/Program.cs:59). History is bounded by entry count and bytes and clears arrays at [PronunciationAttemptHistoryService.cs](../../../src/LearnLuxembourgish.Shared/Services/PronunciationAttemptHistoryService.cs:114). |
| FR-019 and CC-008 | PASS | RIFF metadata is parsed, only PCM16 is accepted, channels are mixed to mono, sample rate is normalized to 16 kHz, and malformed or unsupported input is rejected at [AudioPreprocessingService.cs](../../../src/LearnLuxembourgish.Shared/Services/AudioPreprocessingService.cs:39). |
| CC-004, CC-005, and CC-006 | PASS AT AUTOMATED LEVEL | Shared scoring and semantic policy preserve low numeric results as valid advisory outcomes. No phoneme or native-equivalence claim is produced. Physical speech variation remains covered only by deterministic speech-like tests and physical acceptance. |
| CC-007 | PASS | Reference preparation validates provider content type, canonicalizes PCM WAV, and caches by prompt identity and cache version. |

### Capture and Cleanup

| Concern | Status | Evidence |
|---|---|---|
| Android native capture | PASS | Real `AudioRecord` capture, stop, cancellation token, byte cap, WAV encoding, release, and disposal are implemented. |
| Windows native capture | PASS AT CODE LEVEL | Real `MediaCapture`, stop, byte bound, release, and disposal are implemented. Packaged permission declaration remains missing. |
| Duration limit | PASS | The shared native wrapper starts an automatic stop monitor from the configured duration at [PlatformRecordingCaptureService.cs](../../../src/LearnLuxembourgish.Shared/Services/PlatformRecordingCaptureService.cs:39). |
| Byte limit | PASS | The platform wrapper rejects over-limit canonical output at [PlatformRecordingCaptureService.cs](../../../src/LearnLuxembourgish.Shared/Services/PlatformRecordingCaptureService.cs:113), and Web accepts a bounded JavaScript stream at [WebRecordingCaptureService.cs](../../../src/LearnLuxembourgish.Web/Services/WebRecordingCaptureService.cs:35). |
| Cancellation and stop cleanup | PASS | Native stop uses cleanup paths independent of a canceled caller. Browser `disposeSession` stops recorder and tracks. |
| Placeholder capture paths | PASS | No synthetic or placeholder recording fallback remains in the pronunciation implementation. |

### Audio Canonicalization

| Scenario | Status | Evidence |
|---|---|---|
| 22,050 Hz mono PCM16 WAV | PASS | Resampled to mono 16 kHz PCM16 with 16,000 output samples. Test: [PronunciationAudioCanonicalizationTests.cs](../../../tests/LearnLuxembourgish.Tests/PronunciationAudioCanonicalizationTests.cs:9). |
| Stereo PCM16 WAV | PASS | Channels are mixed deterministically to mono. Test: [PronunciationAudioCanonicalizationTests.cs](../../../tests/LearnLuxembourgish.Tests/PronunciationAudioCanonicalizationTests.cs:24). |
| Malformed RIFF bounds | PASS | Truncated and inconsistent RIFF data is rejected. Test: [PronunciationAudioCanonicalizationTests.cs](../../../tests/LearnLuxembourgish.Tests/PronunciationAudioCanonicalizationTests.cs:41). |
| Compressed and unsupported formats | PASS | Non-WAV bytes, unsupported encoding, invalid channel count, and non-PCM16 bit depth are rejected before scoring. Tests: [PronunciationAudioCanonicalizationTests.cs](../../../tests/LearnLuxembourgish.Tests/PronunciationAudioCanonicalizationTests.cs:51). |

### Privacy and Retention

| Concern | Status | Evidence |
|---|---|---|
| Web mutable service isolation | PASS | Per-circuit history, orchestrator, comparison, replay, capture, and permission instances are isolated. Test: [PronunciationPrivacyLifecycleTests.cs](../../../tests/LearnLuxembourgish.Tests/PronunciationPrivacyLifecycleTests.cs:65). |
| Attempt limits | PASS | History evicts by entry count and retained byte total. |
| Reset and disposal clearing | PASS | The component clears learner arrays and history on reset or disposal at [PronunciationComparison.razor](../../../src/LearnLuxembourgish.Shared/Components/Pages/PronunciationComparison.razor:407). History clears retained arrays at [PronunciationAttemptHistoryService.cs](../../../src/LearnLuxembourgish.Shared/Services/PronunciationAttemptHistoryService.cs:114). |
| External data transfer | PASS | D'Sproochmaschinn receives prompt text. No external scoring API is called. Web learner audio remains within the accepted app-controlled Interactive Server boundary. |

## Build and Test Verification

| Command | Result |
|---|---|
| `dotnet test tests/LearnLuxembourgish.Tests/LearnLuxembourgish.Tests.csproj --no-restore --nologo` | PASS, 114 passed, 0 failed |
| `dotnet build src/LearnLuxembourgish.Web/LearnLuxembourgish.Web.csproj --nologo` | PASS |
| `dotnet build src/LearnLuxembourgish.Mobile/LearnLuxembourgish.Mobile.csproj -f net10.0-android --nologo` | PASS |
| `dotnet build src/LearnLuxembourgish.Mobile/LearnLuxembourgish.Mobile.csproj -f net10.0-windows10.0.19041.0 --nologo` | PASS |
| IDE diagnostics for pronunciation scope | No source compile or lint errors. NuGet advisory diagnostics remain in the repository. |
| `git diff --check` | FAIL for trailing whitespace and one extra blank line at end of file. These are non-blocking formatting findings. |

The build commands prove compilation of Android and Windows targets. They do not prove a packaged Windows deployment has microphone consent or that either native backend can capture audio on physical hardware.

## Current Findings

### Major

- **F-017: The packaged Windows application does not declare microphone access.**
  - Expected: The Windows release package declares the microphone device capability required by `MediaCapture` because release builds retain MSIX packaging.
  - Found: [Package.appxmanifest](../../../src/LearnLuxembourgish.Mobile/Platforms/Windows/Package.appxmanifest:50) contains only `runFullTrust` and `internetClient`. It has no `DeviceCapability Name="microphone"`. Debug uses unpackaged output through [LearnLuxembourgish.Mobile.csproj](../../../src/LearnLuxembourgish.Mobile/LearnLuxembourgish.Mobile.csproj:18), so the successful Windows Debug build does not validate the packaged permission contract.
  - Impact: A packaged Windows release can fail to obtain microphone access even though the capture backend compiles and the permission service is wired.
  - Suggested fix: Add the Windows microphone device capability to the package manifest, then run a packaged Windows build and microphone acceptance on the target deployment.

- **F-018: Closure tasks remain unchecked after the implementation and verification evidence were completed.**
  - Expected: A closure decision uses a task tracker that truthfully reflects current code and verification.
  - Found: The native capture hardening task and the focused/full verification task remain unchecked at [tasks.md](tasks.md:101) and [tasks.md](tasks.md:102), even though the capture lifecycle implementation, 114 tests, Android build, Windows build, and Web build now exist.
  - Impact: The feature has no internally consistent closure record. A future implementation phase can incorrectly treat completed work as outstanding, or overlook the one real manifest blocker.
  - Suggested fix: Correct the two task statuses after adding the Windows capability, completing packaged acceptance, and recording the accepted physical-device limitation. The final closure section in this review log can then be updated with the final result.

### Minor

- **F-019: The current diff does not pass the whitespace check.**
  - Evidence: `git diff --check` reports trailing whitespace in the pronunciation spec and ADR plus a new blank line at [PronunciationComparison.razor](../../../src/LearnLuxembourgish.Shared/Components/Pages/PronunciationComparison.razor:494).
  - Impact: Non-blocking repository hygiene issue.
  - Suggested fix: Remove the reported whitespace without changing behavior.

## Accepted Risks

- **Interactive Server audio transfer**: Web learner audio leaves the browser and is processed in the authenticated application Web circuit. This was explicitly approved in the amended ADR and is bounded by scoped lifetime, byte limits, reset, and disposal cleanup.
- **Physical microphone acceptance**: Android and Windows consent prompts, drivers, acoustic capture quality, and packaged deployment behavior were not exercised in this recheck. This is an accepted environment limitation and does not change the current automated closure verdict. Physical-device acceptance remains recommended before production release.
- **Reference quality and score calibration**: D'Sproochmaschinn generated speech and provisional score bands remain phase-one limitations. The UI and spec keep feedback advisory and non-certifying.
- **Existing dependency advisories**: The verification runs report existing transitive NuGet advisories, including `Microsoft.Extensions.Validation` and `System.Security.Cryptography.Pkcs`. They are not introduced by the pronunciation implementation but remain repository release-security work.
- **Formatting debt**: A final `git diff --check` remains part of pull-request preparation; any residual whitespace-only finding is non-blocking.

## Reasoning

| # | Decision | Applied principle | Alternatives considered | Justification | Confidence |
|---|---|---|---|---|---|
| 1 | Close the feature with accepted risks rather than retain a Major blocker | Evidence-based review | Keep `NOT_READY` until physical-device execution | The documented implementation blockers are resolved and builds/tests pass. Physical acceptance is explicitly accepted as an environment limitation. | High |
| 2 | Classify both remaining whitespace defects as Minor | Proportional severity | Treat formatting as a release blocker | They make `git diff --check` fail but do not affect compilation, runtime behavior, privacy, or requirements. | High |

## Final Verdict

**READY_WITH_ACCEPTED_RISKS**

Proceed with commit or pull request preparation after the two whitespace-only defects are cleaned by an authorized implementation change. No critical or major remediation remains.

---

# NuGet Security Remediation: Pronunciation Comparison Closure

**Date**: 2026-12-25
**Result**: PASSED

The NuGet vulnerability audit now reports no known vulnerable packages in the AppHost or application and test dependency graphs. The remediation updates the .NET 10 framework packages to 10.0.16 patch releases, Identity.Web to 4.19.0, Identity.Client to 4.94.0, Aspire to 13.6.5, and the transitive YamlDotNet override to 18.1.2.

The Aspire upgrade remains compatible with the current `net10.0` AppHost. Build validation produced only unrelated compiler and Aspire configuration warnings. No NuGet advisory warnings remain.
