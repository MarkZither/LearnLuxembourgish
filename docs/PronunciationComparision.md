# Pronunciation Comparison

## Overview

The feature lets a learner record a Luxembourgish prompt, compare the attempt with prepared reference audio, and receive advisory similarity feedback. Mobile and Web share the same result semantics, but their processing boundaries differ.

- Mobile capture, preprocessing, replay, and comparison run in the Mobile process.
- Web capture runs in the browser. The recording is transferred through the authenticated Interactive Server circuit and compared in the Web server process.
- Neither client calls an external pronunciation or scoring API.
- D'Sproochmaschinn receives prompt text for reference generation and never receives learner audio.
- Learner audio is not persisted and is not used for model training by default.

## User flow

1. The learner selects a prompt and listens to the reference audio.
2. The application checks microphone permission and starts platform-specific capture.
3. Mobile captures mono PCM16 audio through `AudioRecord` on Android or `MediaCapture` on Windows. Web converts browser capture into WAV.
4. The recording is canonicalized to mono 16 kHz PCM16 WAV.
5. Recording validation rejects silence, short input, clipping, and unsupported or malformed media before scoring.
6. The shared in-process scorer compares normalized amplitude envelopes and returns a numeric advisory score and feedback band.
7. The learner can replay reference or attempt audio and start another attempt within the bounded active session.

## Audio processing contract

Supported input is RIFF/WAVE PCM16 audio. The preprocessing service validates container and format metadata, mixes multiple channels to mono, resamples to 16 kHz with linear interpolation, trims silence, and normalizes amplitude.

Unsupported encoding, invalid chunk bounds, inconsistent WAV metadata, compressed media, non-PCM16 bit depth, and malformed input are rejected. Compressed formats are not interpreted as raw PCM.

The phase-one scorer compares normalized amplitude envelopes. It does not use MFCC extraction, dynamic time warping, NWaves, phoneme recognition, speech recognition, or a neural model. Score bands are provisional and are intended as learning feedback rather than an objective pronunciation percentage.

## Recording and cancellation

### Mobile

- Android uses `AudioRecord` with mono 16 kHz PCM16 capture.
- Windows uses `MediaCapture` and an in-memory WAV stream.
- The platform wrapper enforces configured duration and byte limits.
- Stop and disposal release native capture resources even when the original caller token is canceled.
- Audio permission is requested and mapped to learner guidance.

Physical microphone acceptance on Android and Windows requires supported hardware. A successful compile validates the platform integration surface but does not prove device permission prompts, driver behavior, or acoustic capture quality.

### Web

- Browser JavaScript owns `MediaRecorder` and releases microphone tracks when recording stops, is canceled, or the circuit session is disposed.
- The Web recording service copies the browser stream into bounded server memory.
- The comparison, history, replay, capture, and permission services are scoped to the Interactive Server circuit.
- The active recording and history are bounded by configured duration, entry count, and byte limits.
- A circuit disposal or explicit reset clears retained learner audio.

## Privacy and retention

- Mobile learner audio stays in the Mobile process.
- Web learner audio may leave the browser only for the authenticated Interactive Server circuit used by the learner.
- Learner audio is kept in memory for the active scope and is not written to the application database or an external provider.
- Attempt history stores independent retry outcomes but evicts old entries when count or byte limits are reached.
- Reset and disposal clear retained learner audio.
- Reference cache data is process-scoped shared material and contains prepared reference audio rather than learner attempts.
- The external reference provider receives prompt text only.

## Invalid and unavailable recording behavior

The learner receives retry guidance for:

- silent or too-short recordings;
- heavily clipped recordings;
- malformed or unsupported WAV input;
- denied microphone permission;
- unavailable capture hardware;
- reference preparation failures;
- cancellation or resource failures.

Invalid outcomes suppress normal score rendering.

## D'Sproochmaschinn reference risk

D'Sproochmaschinn is practical for phase-one reference generation, but its generated voice can vary in pacing, vocal character, and clarity. The score therefore remains advisory and non-certifying.

The reference source is behind `IReferenceAudioSourceService`. A curated human-reference library can replace the provider without changing the shared scoring result model. That future migration must preserve prompt-only provider requests, cache versioning, semantic policy, and learner retention rules.

## Verification scope

Automated verification covers malformed WAV handling, 22,050 Hz resampling, stereo-to-mono conversion, unsupported formats, noisy speech-like input, history bounds, capture cancellation, and Web circuit lifetime isolation. Mobile platform builds validate Android and Windows compilation. Physical-device microphone behavior remains an environment-specific acceptance step.

## Related documents

- [Feature specification](features/pronunciation-comparison/spec.md)
- [Tasks](features/pronunciation-comparison/tasks.md)
- [Architecture decision](architecture/decisions/0006-pronunciation-local-scoring-strategy.md)

## Out of scope

- Phoneme recognition
- Word-level forced alignment
- Luxembourgish speech-to-text
- Neural pronunciation assessment
- ONNX model integration
- Accent classification
- Automatic correction of individual sounds
- Teacher-grade pronunciation certification
- LLM-generated explanations
- External pronunciation or scoring APIs

