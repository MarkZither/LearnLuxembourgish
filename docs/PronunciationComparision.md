# Local Pronunciation Comparison

## Overview

This feature lets learners record a pronunciation attempt for a Luxembourgish prompt, compare it to a local reference, and receive advisory feedback without sending audio to a remote scoring service. The experience is designed to work in both the Mobile and Web clients while preserving the same core semantics across both surfaces.

## User flow

1. The learner sees the prompt and can listen to the reference audio.
2. The learner records a speaking attempt and the app validates the capture.
3. The app prepares and normalizes the reference audio from the active client cache or reference source.
4. The local comparison pipeline measures how closely the learner audio matches the prepared reference under reasonable variation in speaking speed, pitch, and microphone volume.
5. The result is rendered as a valid or invalid attempt with simple learner-friendly guidance.
6. The learner can replay the reference or the last attempt and immediately try again without reloading the exercise.

## Local-only processing and limits

- The comparison runs locally in the active client after the reference audio is available.
- The feature is intentionally advisory and does not claim to measure phoneme-level correctness or native-likeness.
- Learner-facing feedback is framed as a similarity signal, not as an objective pronunciation verdict.
- Invalid recordings are rejected before score calculation, including silent, too-short, or clipped captures.
- A cancelled attempt or a device resource failure returns the experience to a safe, ready state without showing a normal score.

## Device and permission behavior

- The app should prompt the learner to allow microphone access when the device or browser does not provide it.
- If recording fails because the device is unavailable, the application should keep the interface responsive and return retry guidance.
- If comparison is interrupted or the device cannot complete processing, the app logs the failure and asks the learner to try again.
- The comparison flow stays local and does not require server-side speech recognition or model inference.

## D'Sproochmaschinn reference risk and future migration path

D'Sproochmaschinn is used as the initial phase-one reference source because it is available and practical for local bootstrap work. This comes with a known risk: the generated reference voice may not match a learner's exact pace, speaking style, or vocal quality. That can influence perceived fairness even when the local comparison logic is otherwise sound.

The product should treat this as a temporary quality constraint, not a product requirement. The current design keeps the scoring contract and result semantics stable by isolating the reference source behind a replaceable abstraction. The migration path is to introduce a curated human-reference library or a curated local audio pack behind the same interface while keeping the same validity rules, score-band semantics, and learner guidance wording.

## Implementation notes

- The UI does not imply that the score represents an objective native accent match.
- The reference cache remains local and keyed by prompt identity to avoid repeated retrieval in the same session.
- Comparison logic uses general acoustic similarity rather than a claim of exact phonetic correctness.
- Future improvements can swap in a higher-quality reference source without changing the learner-facing result model.

## Related documents

- [docs/features/pronunciation-comparison/spec.md](features/pronunciation-comparison/spec.md)
- [docs/features/pronunciation-comparison/tasks.md](features/pronunciation-comparison/tasks.md)
- [docs/architecture/decisions/0006-pronunciation-local-scoring-strategy.md](architecture/decisions/0006-pronunciation-local-scoring-strategy.md)
- Moderate speaking-speed differences are handled by DTW.
- Silence and unrelated speech receive poor or invalid results.
- Repeated identical input gives stable results.
- Processing completes without noticeable UI blocking.
- Scoring thresholds are configurable.
- The UI clearly describes the result as similarity-based feedback.
- Pronunciation code is isolated behind IPronunciationScorer.
- No Python, cloud service, LLM or neural model is required.


Out of Scope
Do not implement during this phase:

- Phoneme recognition
- Word-level forced alignment
- Luxembourgish speech-to-text
- Neural pronunciation assessment
- ONNX model integration
- Accent classification
- Automatic correction of individual sounds
- Teacher-grade pronunciation certification
- LLM-generated explanations
- Cloud processing
These may be considered separately after the acoustic MVP has been tested and calibrated.


Implementation Order

1. Add and pin package dependencies.
2. Implement recording and audio-format conversion.
3. Implement preprocessing and validation.
4. Implement MFCC extraction with NWaves.
5. Implement constrained DTW.
6. Implement provisional score calibration.
7. Build the pronunciation scoring service.
8. Integrate the service into the exercise UI.
9. Add diagnostics and unit tests.
10. Test on physical Android devices.
11. Collect a small calibration dataset.
12. Adjust thresholds and weighting based on observed results.

### Writing approach
The handoff separates architecture, scoring, calibration and completion criteria so Copilot can implement it incrementally without drifting into the neural phase. It also marks all score thresholds as provisional, avoiding a misleading claim that acoustic similarity is an objective pronunciation percentage.



The handoff separates architecture, scoring, calibration and completion criteria so Copilot can implement it incrementally without drifting into the neural phase. It also marks all score thresholds as provisional, avoiding a misleading claim that acoustic similarity is an objective pronunciation percentage.

