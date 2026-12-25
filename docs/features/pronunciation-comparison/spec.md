# Feature Specification: In-Process Pronunciation Comparison

**Created on**: 2026-10-02
**Updated on**: 2026-12-24
**Status**: Approved

## Executive Summary

- **Objective**: Enable learners to record their pronunciation of a Luxembourgish word or phrase and receive immediate in-process similarity feedback.
- **Primary user**: Luxembourgish learner using pronunciation practice in both Mobile and Web experiences.
- **Value delivered**: Provides low-latency speaking practice without an external pronunciation or scoring API.
- **Scope**: Recording, reference preparation and caching, canonical WAV preprocessing, similarity scoring tolerant to normal speaking variation, retry and replay, invalid recording handling, semantic parity between Mobile and Web, bounded in-memory attempt retention, and initial use of D'Sproochmaschinn generated reference audio.
- **Primary success criterion**: Most learners can complete one record, compare, and retry cycle in a single session on Mobile and Web and receive understandable feedback without external scoring dependencies.

## Non-Scope

- Phoneme-level correctness claims or articulation diagnosis at sound-unit granularity.
- Speech recognition, transcription, or grammar correction based on spoken audio.
- An external pronunciation API, remote scoring service, or third-party model inference.
- Sending learner audio to D'Sproochmaschinn or any other reference provider.
- Default persistence of learner audio, model training, or cross-session reuse of attempts.
- Pass or fail certification of accent quality or native-likeness claims.
- Detailed visual proof interfaces intended to imply objective pronunciation truth.
- Creation of a production human-speaker reference corpus in phase one.

## Assumptions

- Mobile capture, preprocessing, replay, and scoring run in the Mobile process.
- Web capture begins in the browser and the resulting learner audio may cross the authenticated Interactive Server circuit for in-process comparison on the Web server.
- The Web processing path uses circuit-scoped mutable services. Stateless reference material and provider infrastructure may use process-scoped services.
- Learner attempts remain in bounded in-memory state for the active scope and are cleared on reset or disposal.
- D'Sproochmaschinn receives prompt text for reference generation. It does not receive learner audio, authentication material, learner identifiers, attempt history, or comparison results.
- Learners may speak faster or slower than the reference and may use varied pitch and recording volume.
- Feedback labels and score bands are provisional and may be recalibrated after broader real-speaker evaluation.
- Mobile and Web can differ in control layout while preserving the same core journey and result semantics.
- The reference provider is replaceable so curated human reference recordings can be introduced later without changing scoring semantics.

### Phase-one reference quality risks and migration path

- D'Sproochmaschinn-generated reference audio is suitable for an initial release, but it can vary in pacing, vocal character, and clarity across prompts and playback conditions. The feature remains advisory and non-certifying.
- Learners may interpret a score as a statement about accent quality or phoneme precision. Wording must remain similarity-oriented and non-native-equivalence.
- The migration path keeps the scoring contract and feedback semantics stable while replacing the source behind `IReferenceAudioSourceService` with a curated reference library or approved local audio pack.
- A future migration must preserve cache versioning, `PronunciationComparisonOutcome` semantics, prompt-only provider requests, and bounded learner-audio retention.

## User Scenarios and Tests

### User Story 1 - Compare My Pronunciation (Priority: P1)

A learner records a speaking attempt for the displayed Luxembourgish prompt and receives an overall result with understandable feedback in Mobile or Web.

**Why this priority**: This is the core learning outcome and the minimum feature slice that provides immediate value.

**Independent Test**: On Mobile and Web, complete one full prompt attempt from reference playback through recording and comparison, then verify a valid score and feedback are shown.

**Acceptance Scenarios**:

1. **Given** a visible prompt with prepared reference audio, **When** the learner records and submits an attempt in Mobile, **Then** the Mobile process returns an overall score and learner-friendly feedback.
2. **Given** a visible prompt with prepared reference audio, **When** the learner records and submits an attempt in Web, **Then** the Web server processes the audio in the authenticated Interactive Server circuit and returns an overall score and learner-friendly feedback.
3. **Given** a valid learner attempt spoken with moderate speed difference from reference, **When** comparison runs, **Then** the result remains valid and does not fail solely due to timing variation.

---

### User Story 2 - Handle Invalid Recordings Safely (Priority: P2)

A learner receives clear guidance when the recording is silent, too short, malformed, clipped, or otherwise unusable.

**Why this priority**: Invalid audio is common across devices and browsers and must not produce misleading learning results.

**Independent Test**: On Mobile and Web, submit silent and very short recordings and verify that no pronunciation score is shown and clear retry guidance is provided.

**Acceptance Scenarios**:

1. **Given** a silent recording, **When** the learner submits it, **Then** the system marks the attempt invalid and requests a retry.
2. **Given** a recording below the minimum usable duration, **When** comparison is requested, **Then** the system returns invalid recording feedback instead of a pronunciation score.
3. **Given** malformed or clipped audio, **When** comparison is requested, **Then** the system returns invalid recording feedback and prevents score display.

---

### User Story 3 - Retry and Replay for Improvement (Priority: P3)

A learner can replay reference and attempt audio and try again quickly after receiving feedback.

**Why this priority**: Iterative practice is essential for skill improvement and session engagement.

**Independent Test**: On Mobile and Web, complete one attempt, replay reference and attempt, record again, and confirm a second independent result appears.

**Acceptance Scenarios**:

1. **Given** a completed attempt with a result, **When** the learner selects try again, **Then** a new recording cycle starts without reloading the exercise context.
2. **Given** a completed attempt, **When** the learner replays reference and personal recording, **Then** both are available during the active scope.
3. **Given** multiple retries in one session, **When** each attempt is compared, **Then** each attempt returns a separate valid or invalid outcome within the configured history bounds.

---

### User Story 4 - Preserve Cross-Client Result Semantics (Priority: P2)

A learner receives equivalent interpretation of outcomes across Mobile and Web for the same prompt and attempt quality.

**Why this priority**: Learners may switch clients and need trustworthy, consistent learning signals.

**Independent Test**: For controlled test inputs representing valid, invalid, and borderline attempts, verify that Mobile and Web produce the same validity classification and score band mapping.

**Acceptance Scenarios**:

1. **Given** equivalent valid input quality, **When** comparison is completed on Mobile and Web, **Then** both clients show the same feedback band semantics.
2. **Given** an invalid attempt condition, **When** comparison is completed on Mobile and Web, **Then** both clients classify the attempt as invalid and suppress normal score display.
3. **Given** a prompt retried multiple times, **When** results are viewed across clients, **Then** each client presents results using the same meaning for score and feedback bands.

---

### Edge Cases

- Recording contains only long leading or trailing silence.
- WAV input is malformed, uses an unsupported encoding, is stereo, or uses a non-16 kHz sample rate.
- Learner attempt duration is much longer than reference due to pauses.
- Prompt is a very short word with minimal rhythm information.
- Reference cache entry is missing or stale after prompt selection.
- Learner cancels recording or comparison before completion.
- Browser or device microphone permission is denied or withdrawn mid-session.
- Attempt history reaches the configured entry or byte limit.

### Failure Modes

- If reference preparation fails, comparison is blocked and the learner receives a retry or reload instruction.
- If D'Sproochmaschinn reference retrieval is unavailable and no cached reference exists, comparison is blocked with an unavailable reference message.
- If comparison is canceled, no partial score is shown and the experience returns to a ready state.
- If preprocessing receives malformed or unsupported media, comparison returns an explicit invalid outcome without interpreting compressed bytes as PCM.
- If device or server resources are constrained, the experience reports that comparison could not be completed and releases retained capture state.

## Requirements

### Functional Requirements

- **FR-001**: The system MUST allow the learner to record a pronunciation attempt for the current Luxembourgish prompt in Mobile and Web experiences.
- **FR-002**: The system MUST allow the learner to play the reference audio and the learner recording during the active exercise scope.
- **FR-003**: The system MUST compare learner and reference audio in process and return an overall score from 0 to 100 for valid attempts. Mobile comparison MUST run in the Mobile process. Web comparison MAY run in the authenticated Interactive Server circuit after browser capture is transferred to that circuit.
- **FR-004**: The system MUST provide learner-friendly feedback text associated with score bands for valid attempts.
- **FR-005**: The system MUST tolerate reasonable differences in speaking speed, pitch, and recording volume when computing valid comparison results.
- **FR-006**: The system MUST reject unusable attempts and return invalid recording feedback when speech is absent, the format is invalid, or quality thresholds are not met.
- **FR-007**: The system MUST prevent pronunciation scoring for invalid attempts and MUST NOT display a normal comparison score for them.
- **FR-008**: The system MUST support a repeatable retry flow so learners can submit multiple attempts for the same prompt in one session.
- **FR-009**: The system MUST keep the interface responsive and MUST allow cancellation before comparison completes.
- **FR-010**: The system MUST prepare and cache reference audio by stable prompt identity in the active process context so repeated attempts avoid repeated provider retrieval.
- **FR-011**: The system MUST NOT use an external pronunciation or scoring API and MUST NOT send learner audio to D'Sproochmaschinn or another third party.
- **FR-012**: The system MUST avoid claims of phoneme-level correctness, accent percentage accuracy, or native-speaker equivalence.
- **FR-013**: The system MUST preserve equivalent result semantics between Mobile and Web for validity classification and feedback band meaning.
- **FR-014**: The system MUST surface clear microphone access guidance when recording cannot start because permission is unavailable.
- **FR-015**: The system MUST use D'Sproochmaschinn-generated audio as the initial reference source and MUST send only the prompt text to that provider.
- **FR-016**: The system MUST isolate reference audio sourcing behind a provider abstraction so a human reference library can replace D'Sproochmaschinn without changing result semantics.
- **FR-017**: The system MUST retain Web learner audio only in bounded in-memory, circuit-scoped state during the active exercise.
- **FR-018**: The system MUST clear retained learner audio and attempt history on reset or scope disposal and MUST NOT persist or use it for model training by default.
- **FR-019**: The system MUST canonicalize supported WAV input to mono 16 kHz PCM16 audio and reject malformed or unsupported formats before scoring.

### Key Entities

- **Pronunciation Prompt**: The word or phrase being practiced, including its reference identity and learner-visible text.
- **Reference Audio Asset**: Canonical audio used as the comparison baseline.
- **Reference Audio Source**: The provider used to obtain reference audio. The phase-one implementation is D'Sproochmaschinn.
- **Learner Attempt**: A single recording for one prompt, including validity state and timing metadata.
- **Comparison Result**: The outcome of one attempt, including score, feedback band, and validity status.
- **Reference Preparation Record**: Cache metadata linking prompt identity to prepared reference material.
- **Client Context**: The Mobile process or authenticated Interactive Server circuit that owns mutable learner state.

## Success Criteria

### Measurable Outcomes

- **SC-001**: At least 90% of learners in pilot sessions complete a full record, compare, and retry cycle without leaving the exercise screen on Mobile and Web.
- **SC-002**: At least 95% of valid attempts return a result within 2 seconds on supported Mobile devices and supported Web deployments.
- **SC-003**: 100% of intentionally silent test recordings are marked invalid and never produce a normal pronunciation score.
- **SC-004**: At least 90% of test attempts with moderate speed variation still produce valid comparison outcomes.
- **SC-005**: At least 85% of pilot learners report that feedback wording is understandable for deciding the next retry action.
- **SC-006**: After first successful reference preparation, repeated attempts for the same prompt complete without additional external retrieval in at least 99% of test sessions.
- **SC-007**: For a shared conformance dataset, at least 98% of attempts produce the same validity classification and feedback band category on Mobile and Web.
- **SC-008**: Web attempt audio is absent from a new circuit scope and is cleared when the prior circuit is disposed.

## Compliance Criteria

### Compliance Cases

| ID | Scenario | Input | Expected Output |
|----|----------|-------|-----------------|
| CC-001 | Happy path valid comparison on Mobile | Prompt with prepared reference plus a clear Mobile recording | Valid result with score from 0 to 100 and feedback text |
| CC-002 | Happy path valid comparison on Web | Prompt with prepared reference plus a clear browser recording | Web circuit returns a valid result with score from 0 to 100 and feedback text |
| CC-003 | Error scenario silent recording | Prepared prompt plus silent learner recording | Invalid result with retry guidance and no normal score |
| CC-004 | Edge scenario speed variation | Prepared prompt plus learner attempt spoken moderately faster or slower | Valid result where timing difference alone does not force invalidation |
| CC-005 | Must not claim phoneme precision | Any valid comparison request | Feedback contains no phoneme-level, accent certainty, or native-equivalence claim |
| CC-006 | Cross-client semantic consistency | Shared conformance input set executed in Mobile and Web | Matching validity classification and feedback band |
| CC-007 | Initial reference source behavior | Prompt requiring new reference preparation | Provider receives only prompt text and canonical PCM WAV is cached for reuse |
| CC-008 | Unsupported reference media | Provider returns malformed, compressed, or non-PCM16 WAV media | Explicit unsupported-reference outcome and no raw scoring |
| CC-009 | Web retention isolation | Two independent Web circuit scopes and disposal of the first | The second scope has no learner history, and the first clears retained audio |

## Invariants

- Mobile scoring remains in the Mobile process. Web scoring remains inside the app-controlled Interactive Server process and does not call an external scoring service.
- Invalid or malformed recordings never produce a normal pronunciation score.
- Feedback remains advisory and non-certifying, with no phoneme-level or native-likeness claims.
- The experience remains interactive while comparison is running or canceled.
- A stable prompt identity maps to at most one active prepared reference cache record per audio format version in a process context.
- Mobile and Web preserve the same meaning for validity states and feedback bands.
- Reference providers receive prompt text only and never receive learner audio.
- Learner audio is bounded, in memory, and cleared when the owning scope is reset or disposed.

## Related Specs

- [grammar-rule-engine](../grammar-rule-engine/spec.md) - Pattern reference for deterministic evaluation language and measurable criteria structure
