# Pronunciation Local Scoring Strategy

**Status**: Accepted
**Date**: 2026-10-04
**Amended**: 2026-12-24

## Context

The pronunciation comparison feature must work in MAUI Mobile and Web without relying on a third-party pronunciation or scoring API. Phase one uses D'Sproochmaschinn generated reference audio, and the implementation must keep that provider replaceable.

The comparison flow needs to remain responsive, support valid recordings with moderate timing variation, reject unusable recordings before scoring, and present the same result semantics on Mobile and Web.

## Priorities and Requirements (ordered)

1. **Private in-process processing**: Learner audio must remain inside application-controlled Mobile or Web processing boundaries and must not reach an external scoring service.
2. **Cross-client semantic parity**: Mobile and Web must classify valid, invalid, and borderline results through the same shared logic.
3. **Ordinary variation tolerance**: Normal timing, pitch, and volume differences should not invalidate a usable attempt.
4. **Replaceable reference source**: D'Sproochmaschinn is a phase-one source rather than a long-term contract.
5. **Clear learner guidance**: Invalid recordings must produce retryable feedback without phoneme-level or native-equivalence claims.

## Options Considered

### Option 1: In-process normalized similarity with reference preparation and caching

Use a shared preprocessing pipeline that validates WAV input, canonicalizes it to mono 16 kHz PCM16, normalizes amplitude, compares amplitude envelopes, and caches prepared reference audio by stable prompt identity.

**Evaluation against priorities**:

- **Private in-process processing**: Strong fit. Scoring runs in Mobile or the Web application process without an external pronunciation API.
- **Cross-client semantic parity**: Strong fit. Both clients use the same shared scoring and semantic policy services.
- **Ordinary variation tolerance**: Adequate fit for the advisory phase-one result. Envelope alignment tolerates moderate timing and loudness differences.
- **Replaceable reference source**: Strong fit. `IReferenceAudioSourceService` isolates provider changes.
- **Clear learner guidance**: Strong fit. Validation and operational failures remain separate from numeric similarity feedback.

### Option 2: External cloud pronunciation API

Send learner audio to a hosted scoring service and return provider-generated labels.

**Evaluation against priorities**:

- **Private in-process processing**: Rejected. It sends learner audio to a third party and adds a remote scoring dependency.
- **Cross-client semantic parity**: Adequate fit if both clients call the same service consistently.
- **Ordinary variation tolerance**: Potentially strong, depending on provider behavior and calibration.
- **Replaceable reference source**: Weak fit because provider scoring and reference sourcing may become coupled.
- **Clear learner guidance**: Uncertain because wording and error behavior depend on the provider.

### Option 3: Rule-only scoring without waveform processing

Assign a result from duration and amplitude heuristics only.

**Evaluation against priorities**:

- **Private in-process processing**: Strong fit.
- **Cross-client semantic parity**: Strong fit.
- **Ordinary variation tolerance**: Rejected. The approach is too brittle for ordinary timing and volume changes.
- **Replaceable reference source**: Adequate fit, but it provides weak comparison behavior.
- **Clear learner guidance**: Weak fit because it produces limited learning feedback.

## Original Decision

On 2026-10-04, the proposed decision selected option 1 for in-process normalized similarity with reference preparation and caching. The original design assumed that Web scoring would execute in the browser as part of its active client.

The shared pipeline preprocesses the reference and learner recordings, compares them with a deterministic similarity routine, and maps the result to shared validity and feedback semantics. D'Sproochmaschinn remains behind `IReferenceAudioSourceService` so a curated reference library can replace it later.

## Amendment: Web Interactive Server Processing Boundary

**Status**: Accepted
**Approval date**: 2026-12-24

### Revised Context

The Web application uses Blazor Interactive Server. Browser capture alone cannot perform the current shared .NET scoring pipeline without introducing a separate WebAssembly boundary or a JavaScript or WASM scoring implementation. The user approved sending Web learner audio through the authenticated Interactive Server circuit for comparison in the Web server process.

### Revised Priorities and Requirements

1. **Product simplicity**: Use one shared .NET scorer for Mobile and Web.
2. **Privacy containment**: Keep learner audio inside the application deployment, bounded in memory, and isolated by circuit scope.
3. **Semantic parity**: Prevent client-specific scoring drift.
4. **External dependency avoidance**: Do not introduce an external scoring service or send learner audio to the reference provider.
5. **Future portability**: Keep the processing boundary explicit so browser-local scoring remains possible later.

### Options Considered for Web

#### Option A: In-process scoring in the Interactive Server circuit

Capture in the browser, transfer canonical recording bytes through the authenticated Interactive Server circuit, and run the shared scorer on the Web server.

**Evaluation against revised priorities**:

- **Product simplicity**: Strong fit. Mobile and Web reuse the same .NET scorer and orchestration code.
- **Privacy containment**: Acceptable with scoped services, bounded history, no default persistence, and disposal cleanup. Learner audio leaves the browser but remains in the app-controlled deployment.
- **Semantic parity**: Strong fit because both clients execute the same implementation.
- **External dependency avoidance**: Strong fit. No third-party scoring service is used.
- **Future portability**: Adequate fit. The recording and comparison interfaces isolate a later browser-local implementation.

#### Option B: Browser-local WASM or JavaScript scoring

Execute preprocessing and scoring in the browser and transfer only the result to the Web server.

**Evaluation against revised priorities**:

- **Product simplicity**: Weak fit. It introduces a separate client runtime or duplicate scoring implementation and additional browser compatibility work.
- **Privacy containment**: Strong fit because learner audio remains in the browser.
- **Semantic parity**: Moderate risk because duplicated implementations must remain numerically and semantically aligned.
- **External dependency avoidance**: Strong fit.
- **Future portability**: Strong fit, but it increases current implementation and verification cost.

### Amended Decision

The system accepts option A for phase one Web delivery.

Mobile captures and scores audio in the Mobile process. Web captures audio in the browser and may transfer that learner recording to the authenticated Interactive Server circuit for in-process server comparison. No external pronunciation or scoring API is called, and no learner audio is sent to D'Sproochmaschinn. The reference provider receives prompt text only.

The Web implementation must register mutable comparison, replay, capture, permission, and history services as circuit-scoped services. Attempt history must be bounded by entry count and bytes, remain in memory only, and clear retained audio on reset or scope disposal. Stateless shared preprocessing and scoring dependencies may remain process-scoped only when they retain no learner-specific state.

Browser-local Web scoring remains a valid future option if privacy policy, browser performance requirements, or duplication management changes. Adopting it would require a new amendment because it changes the current processing boundary and verification model.

### Consequences

**Advantages**:

- One shared .NET scorer reduces implementation drift between Mobile and Web.
- The Web flow is simpler to deliver and diagnose than a separate WASM or JavaScript scorer.
- The reference provider remains isolated and receives only prompt text.
- Circuit-scoped history prevents learner audio from crossing between active Web sessions.

**Tradeoffs**:

- Learner audio leaves the browser and is processed on the Web server.
- The server must enforce bounded memory use, circuit isolation, secure transport, and disposal cleanup.
- Web verification must cover both recording transfer and per-circuit privacy lifetime.
- A later move to browser-local scoring will require a new boundary implementation.

## Implementation Notes

- Supported WAV input is canonicalized to mono 16 kHz PCM16 before validation and scoring.
- Malformed, compressed, or unsupported media is rejected with an explicit diagnostic.
- Invalid or silent recordings never produce a normal score.
- Numeric low scores remain valid advisory results.
- Feedback remains advisory and non-certifying.
- Reference audio is cached by prompt identity and format version.
- Learner attempt history is circuit scoped, bounded, and disposable.

## References

- [Feature specification](../../features/pronunciation-comparison/spec.md)
- [Tasks](../../features/pronunciation-comparison/tasks.md)
