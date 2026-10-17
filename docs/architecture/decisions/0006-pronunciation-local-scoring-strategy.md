# Pronunciation Local Scoring Strategy

**Status**: Proposed
**Date**: 2026-10-04

## Context

The pronunciation comparison feature must work in both the MAUI Mobile app and the Web app without relying on cloud inference for scoring. The first release uses D'Sproochmaschinn-generated reference audio, but the system must preserve a provider abstraction so curated human recordings can replace it later without changing the learner-facing result semantics.

The comparison flow needs to remain responsive, support valid recordings with moderate timing variation, and treat invalid recordings as retryable rather than as scoreable pronunciation results. The scoring approach also must be consistent across Mobile and Web so a learner interprets the same outcomes regardless of client.

## Priorities and Requirements (ordered)

1. **Local-first learning** — Comparison must run locally in the active client to keep latency low and avoid cloud-dependent scoring.
2. **Cross-client semantic parity** — Mobile and Web must classify valid, invalid, and borderline results the same way.
3. **Robustness to ordinary variation** — Normal timing, pitch, and volume differences should not invalidate a valid attempt.
4. **Replaceable source strategy** — D'Sproochmaschinn is a phase-one source, not the long-term contract.
5. **Clear learner guidance** — Invalid recordings should produce retryable feedback without claiming phoneme-level certainty.

## Options Considered

### Option 1: Local normalized similarity with reference preparation and caching

Use an in-client preprocessing pipeline that trims silence, normalizes amplitude, compares waveform alignment via a lightweight similarity routine, and caches prepared reference audio by prompt identity.

**Evaluation against priorities**:
- **Local-first learning**: ✅ Strong fit; all scoring remains local to the current client.
- **Cross-client semantic parity**: ✅ Same shared algorithm and contract can be used in both clients.
- **Robustness to ordinary variation**: ✅ A normalized similarity strategy handles moderate timing and loudness changes without requiring a model.
- **Replaceable source strategy**: ✅ The reference provider abstraction isolates the source from the scoring logic.
- **Clear learner guidance**: ✅ Invalid recordings can be rejected before scoring and mapped to a retry message.

### Option 2: Cloud pronunciation API for every comparison

Send learner audio to a hosted service for scoring and return cloud-generated labels.

**Evaluation against priorities**:
- **Local-first learning**: ❌ Violates the product requirement to keep scoring local and private.
- **Cross-client semantic parity**: ⚠️ Can be consistent, but only if both clients call the same service and the configuration matches.
- **Robustness to ordinary variation**: ✅ Strong if the cloud provider is available.
- **Replaceable source strategy**: ⚠️ The source and scoring are coupled in one pipeline.
- **Clear learner guidance**: ⚠️ Possible, but reliant on remote provider behavior and availability.

### Option 3: Rule-only scoring without local waveform processing

Use simple duration and amplitude heuristics to assign a score and validity.

**Evaluation against priorities**:
- **Local-first learning**: ✅ Can stay local, but not very expressive.
- **Cross-client semantic parity**: ✅ Easy to enforce in one shared routine.
- **Robustness to ordinary variation**: ❌ Too brittle for moderate timing and volume differences.
- **Replaceable source strategy**: ✅ Source isolation is simple, but scoring quality is poor.
- **Clear learner guidance**: ⚠️ Can show invalid states, but provides weak learning feedback.

## Decision

Option 1: Local normalized similarity with reference preparation and caching.

The feature will compute pronunciation scores locally in the active Mobile or Web client using a shared comparison pipeline that preprocesses both the reference and learner recordings, compares them with a deterministic similarity routine designed for moderate speed and loudness variation, and then translates the result into validity and feedback semantics that are the same on both clients.

The reference provider remains behind `IReferenceAudioSourceService`, with D'Sproochmaschinn as the initial implementation. Future curated human references can replace that implementation without changing the scoring contract, score bands, or learner-visible wording.

## Implementation Notes

The Foundational phase implements the local comparison skeleton in the shared library and wires it into both clients. The orchestration layer is intentionally simple and deterministic so the rest of the feature can evolve without reworking score semantics.

The design keeps the following rules explicit:
- local scoring stays in the current client once reference audio is available;
- invalid or silent recordings never produce a normal score;
- feedback remains advisory and non-certifying;
- the D'Sproochmaschinn provider is isolated behind the abstraction layer.

## References

* [Feature spec](../features/pronunciation-comparison/spec.md)
* [Tasks](../features/pronunciation-comparison/tasks.md)
