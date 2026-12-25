# Task List: In-Process Pronunciation Comparison

## Phase 1: Setup

- [x] Add pronunciation comparison configuration defaults for thresholds, cache version, and cancellation timeout in src/LearnLuxembourgish.Mobile/appsettings.json, src/LearnLuxembourgish.Mobile/appsettings.release.json.template, and src/LearnLuxembourgish.Web/appsettings.json
- [x] Create shared pronunciation comparison model file scaffold in src/LearnLuxembourgish.Shared/Models/PronunciationComparisonModels.cs
- [x] [P] Create pronunciation comparison service interfaces for scoring, validation, replay, and reference caching in src/LearnLuxembourgish.Shared/Services/IPronunciationComparisonService.cs and src/LearnLuxembourgish.Shared/Services/IReferenceAudioCacheService.cs
- [x] [P] Create reference audio source abstraction for provider-swappable sourcing in src/LearnLuxembourgish.Shared/Services/IReferenceAudioSourceService.cs
- [x] [P] Create shared recording and microphone permission abstraction interfaces for Mobile and Web implementations in src/LearnLuxembourgish.Shared/Services/IRecordingCaptureService.cs and src/LearnLuxembourgish.Shared/Services/IMicrophonePermissionService.cs
- [x] Register pronunciation comparison services and dependencies in src/LearnLuxembourgish.Mobile/MauiProgram.cs and src/LearnLuxembourgish.Web/Program.cs

## Phase 2: Foundational

- [x] Create blocking ADR for local scoring algorithm, normalization, acceptance thresholds, and cross-client semantic parity in docs/architecture/decisions/0006-pronunciation-local-scoring-strategy.md
- [x] Implement shared audio preprocessing primitives for trimming silence, level normalization, and sample-rate alignment in src/LearnLuxembourgish.Shared/Services/AudioPreprocessingService.cs
- [x] [P] Implement stable prompt-identity cache key and reference preparation metadata store in src/LearnLuxembourgish.Shared/Services/ReferenceAudioCacheService.cs
- [x] Implement shared comparison orchestration with cancellation support and responsive progress state hooks in src/LearnLuxembourgish.Shared/Services/PronunciationComparisonOrchestrator.cs
- [x] [P] Implement platform-specific recording capture and microphone permission adapters for Mobile and Web in src/LearnLuxembourgish.Mobile/Services/MobileRecordingCaptureService.cs and src/LearnLuxembourgish.Web/Services/WebRecordingCaptureService.cs
- [x] [P] Implement D'Sproochmaschinn reference provider adapter behind the shared reference source abstraction in src/LearnLuxembourgish.Shared/Services/DSproochmaschinnReferenceAudioSourceService.cs

## Phase 3: User Story 1 (P1) - Compare My Pronunciation

### Models
- [x] Add valid comparison result models with score band mapping and advisory feedback text in src/LearnLuxembourgish.Shared/Models/PronunciationComparisonModels.cs

### Services
- [x] Implement local similarity scoring tolerant to moderate speed and pitch variation in src/LearnLuxembourgish.Shared/Services/LocalPronunciationScoringService.cs
- [x] [P] Implement reference audio preparation and cache lookup flow by prompt identity in src/LearnLuxembourgish.Shared/Services/ReferenceAudioPreparationService.cs

### Endpoints
- [x] Create shared pronunciation comparison UI flow with record, submit, and cancel actions in src/LearnLuxembourgish.Shared/Components/Pages/PronunciationComparison.razor
- [x] Add Mobile route host for pronunciation comparison page in src/LearnLuxembourgish.Mobile/Components/Pages/PronunciationComparisonPage.razor
- [x] Add Web route host for pronunciation comparison page in src/LearnLuxembourgish.Web/Components/Pages/PronunciationComparisonPage.razor

### Integration
- [x] Add navigation links to pronunciation comparison in Mobile layout and landing page in src/LearnLuxembourgish.Mobile/Components/Layout/NavMenu.razor and src/LearnLuxembourgish.Mobile/Components/Pages/Home.razor
- [x] Add navigation links to pronunciation comparison in Web layout and landing page in src/LearnLuxembourgish.Web/Components/Layout/NavMenu.razor and src/LearnLuxembourgish.Web/Components/Pages/Home.razor
- [x] Integrate shared UI calls to local comparison orchestrator with responsive progress updates in src/LearnLuxembourgish.Shared/Components/Pages/PronunciationComparison.razor and src/LearnLuxembourgish.Shared/Services/PronunciationComparisonOrchestrator.cs
- [x] Register D'Sproochmaschinn as the default reference source implementation in src/LearnLuxembourgish.Mobile/MauiProgram.cs and src/LearnLuxembourgish.Web/Program.cs

## Phase 4: User Story 2 (P2) - Handle Invalid Recordings Safely

### Models
- [x] Extend comparison models with invalid recording reason codes and learner guidance message fields in src/LearnLuxembourgish.Shared/Models/PronunciationComparisonModels.cs

### Services
- [x] Implement recording validation rules for silence, minimum duration, and clipping detection in src/LearnLuxembourgish.Shared/Services/PronunciationRecordingValidationService.cs
- [x] [P] Implement guardrails to block score computation when validation fails and return invalid outcomes only in src/LearnLuxembourgish.Shared/Services/PronunciationComparisonOrchestrator.cs
- [x] [P] Implement microphone permission state mapping and learner guidance messages for unavailable permission states in src/LearnLuxembourgish.Shared/Services/MicrophonePermissionGuidanceService.cs

### Endpoints
- [x] Add invalid recording feedback states and retry prompts to the shared pronunciation comparison UI in src/LearnLuxembourgish.Shared/Components/Pages/PronunciationComparison.razor
- [x] Ensure invalid submission path suppresses normal score rendering and keeps the screen interactive in src/LearnLuxembourgish.Shared/Components/Pages/PronunciationComparison.razor
- [x] Add explicit Mobile and Web microphone permission guidance views when recording cannot start in src/LearnLuxembourgish.Mobile/Components/Pages/PronunciationComparisonPage.razor and src/LearnLuxembourgish.Web/Components/Pages/PronunciationComparisonPage.razor

### Integration
- [x] Integrate validation service into record-to-compare pipeline before scoring execution in src/LearnLuxembourgish.Shared/Services/PronunciationComparisonOrchestrator.cs
- [x] Wire client-specific permission adapters into dependency injection for Mobile and Web in src/LearnLuxembourgish.Mobile/MauiProgram.cs and src/LearnLuxembourgish.Web/Program.cs

## Phase 5: User Story 4 (P2) - Preserve Cross-Client Result Semantics

### Models
- [x] Add canonical validity and feedback-band semantic models shared by both clients in src/LearnLuxembourgish.Shared/Models/PronunciationComparisonModels.cs

### Services
- [x] Implement shared semantic mapping policy for validity classification and score band interpretation in src/LearnLuxembourgish.Shared/Services/PronunciationSemanticPolicyService.cs
- [x] [P] Implement client context normalization for Mobile and Web comparison inputs prior to scoring in src/LearnLuxembourgish.Shared/Services/PronunciationComparisonInputNormalizationService.cs

### Endpoints
- [x] Apply the same validity and feedback-band rendering rules in the shared comparison UI for both host clients in src/LearnLuxembourgish.Shared/Components/Pages/PronunciationComparison.razor
- [x] Surface consistent semantic labels in Mobile and Web route hosts in src/LearnLuxembourgish.Mobile/Components/Pages/PronunciationComparisonPage.razor and src/LearnLuxembourgish.Web/Components/Pages/PronunciationComparisonPage.razor

### Integration
- [x] Enforce shared semantic policy in orchestration so both clients use one classification path in src/LearnLuxembourgish.Shared/Services/PronunciationComparisonOrchestrator.cs
- [x] Register shared semantic policy and normalization services for both clients in src/LearnLuxembourgish.Mobile/MauiProgram.cs and src/LearnLuxembourgish.Web/Program.cs

## Phase 6: User Story 3 (P3) - Retry and Replay for Improvement

### Models
- [x] Add in-session attempt history and playback metadata models for multiple retries per prompt in src/LearnLuxembourgish.Shared/Models/PronunciationComparisonModels.cs

### Services
- [x] Implement in-session attempt history service to append isolated outcomes for each retry in src/LearnLuxembourgish.Shared/Services/PronunciationAttemptHistoryService.cs
- [x] [P] Implement replay coordination for reference and learner attempt audio sources in src/LearnLuxembourgish.Shared/Services/PronunciationReplayService.cs

### Endpoints
- [x] Add replay reference, replay attempt, and try again actions to shared pronunciation comparison UI in src/LearnLuxembourgish.Shared/Components/Pages/PronunciationComparison.razor
- [x] Implement new-attempt reset behavior that preserves history and starts a clean recording cycle in src/LearnLuxembourgish.Shared/Components/Pages/PronunciationComparison.razor

### Integration
- [x] Integrate retry loop with history tracking so each attempt returns an independent valid or invalid outcome in src/LearnLuxembourgish.Shared/Components/Pages/PronunciationComparison.razor and src/LearnLuxembourgish.Shared/Services/PronunciationAttemptHistoryService.cs
- [x] Ensure replay controls bind to client-specific audio playback capabilities in src/LearnLuxembourgish.Mobile/Components/Pages/PronunciationComparisonPage.razor and src/LearnLuxembourgish.Web/Components/Pages/PronunciationComparisonPage.razor

## Phase 7: Polish and Cross-Cutting Concerns

- [x] Refine learner-facing feedback wording to avoid phoneme-level or native-equivalence claims in src/LearnLuxembourgish.Shared/Components/Pages/PronunciationComparison.razor
- [x] Add structured comparison lifecycle logging for preparation failure, cancellation, permission failure, and device-resource failure paths in src/LearnLuxembourgish.Shared/Services/PronunciationComparisonOrchestrator.cs
- [x] Document Mobile and Web pronunciation comparison flow, limits, and in-process processing boundaries in docs/PronunciationComparision.md
- [x] Document known phase-one risks of D'Sproochmaschinn reference audio and migration path to curated human reference audio in docs/features/pronunciation-comparison/spec.md and docs/PronunciationComparision.md
- [x] Amend the feature specification and ADR-0006 for approved Interactive Server Web comparison, prompt-only provider access, and bounded in-memory retention in docs/features/pronunciation-comparison/spec.md and docs/architecture/decisions/0006-pronunciation-local-scoring-strategy.md
- [x] Harden Android and Windows native capture lifecycle for cancellation, stop, buffer, and disposal safety in src/LearnLuxembourgish.Mobile/Platforms/Android/AndroidAudioCaptureBackend.cs, src/LearnLuxembourgish.Mobile/Platforms/Windows/WindowsAudioCaptureBackend.cs, src/LearnLuxembourgish.Shared/Services/PlatformRecordingCaptureService.cs, and tests/LearnLuxembourgish.Tests/PronunciationCaptureLifecycleTests.cs
- [x] Verify focused and full tests plus Shared, Web, Mobile Windows, and Mobile Android builds, and record the physical-device acceptance limitation in docs/features/pronunciation-comparison/review-log.md and docs/PronunciationComparision.md
- [x] Update .NET 10, Identity, Aspire, and transitive security packages to patched versions, verify vulnerable-package audits are clean, and rerun builds and tests