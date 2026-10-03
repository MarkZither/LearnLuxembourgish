
Below is a self-contained handoff document for GitHub Copilot or another developer. It deliberately limits phase one to local C# audio processing, with no Python, LLM, ASR or neural model.

# Handoff: Local Luxembourgish Pronunciation Scoring, Phase 1

## Objective

Implement an entirely local pronunciation-comparison feature in the existing .NET MAUI application.

The application already retrieves and plays Luxembourgish reference audio generated through D'Sproochmaschinn. The new feature must:

1. Record the learner saying the displayed word or phrase.
2. Compare the recording with the reference audio.
3. Tolerate reasonable differences in speed, pitch, voice and microphone volume.
4. Produce a score and simple learner-friendly feedback.
5. Work locally on Android without Python, cloud services, speech recognition or neural models.

In phase one, reference audio is sourced from D'Sproochmaschinn and treated as a practical bootstrap source. Curated human reference audio is planned for a later phase, and the architecture should keep reference sourcing replaceable.

This phase measures acoustic similarity. It must not claim to perform phoneme-level pronunciation assessment.

---

## Technology Choices

Use:

- .NET MAUI
- C#
- `Plugin.Maui.Audio` for recording
- `NWaves` version `0.9.6` for signal processing and MFCC extraction
- A custom constrained Dynamic Time Warping implementation

Do not use in this phase:

- Python or embedded Python
- OpenPronounce
- ONNX Runtime
- Whisper
- Speech-to-text
- LLMs
- Cloud pronunciation APIs
- Raw waveform correlation as the primary score

Add the following packages:

```xml
<ItemGroup>
  <PackageReference Include="Plugin.Maui.Audio" Version="*" />
  <PackageReference Include*"NWaves" Version="0.9.6" />
</Item*roup>


Resolve Plugin.Maui.Audio to a tested stable version and pin it before merging.


Functional Flow
The pronunciation exercise should follow this flow:

1. Display the Luxembourgish word or phrase.
2. Allow the learner to play the reference audio.
3. Allow the learner to start and stop recording.
4. Process the reference audio and learner recording into the same internal format.
5. Extract comparable acoustic features.
6. Align the feature sequences using constrained Dynamic Time Warping.
7. Calculate acoustic, duration and rhythm scores.
8. Display an overall result and short feedback.
9. Allow the learner to replay both recordings and try again.


Internal Audio Format
Convert both recordings to:

- 16,000 Hz sample rate
- Mono
- 16-bit PCM when stored as WAV
- Normalized float[] samples between -1.0 and 1.0 during processing
Do not assume the D'Sproochmaschinn response already uses this format.
The audio decoder must validate:

- Sample rate
- Channel count
- Bit depth
- Recording duration
- Presence of usable audio
Return a validation failure rather than generating a score from invalid or silent audio.


Suggested Project Structure

Pronunciation*
├── Abstractions/
│   ├── IAudioP*eprocessor.cs
│   ├── IAudioFeatur*Extractor.cs
│   ├── ISequenceAlig*er.cs
│   └── IPronunciationScorer*cs
├── Audio/
│  *├── AudioSample.cs
│  *├── AudioPreprocessor.cs
│  *├── SilenceTrimmer.cs
│  *└── AudioNormalizer.cs
├──*Features/
│   ├── MfccFeatureExtra*tor.cs
│   ├── FeatureFrame.cs
│  *└── Feature*equence.cs
├── Alignment/
│  *├── ConstrainedDtwAligner.cs
│  *└── DtwAlignmentResult.cs
├── Scor*ng/
│  *├── MfccDtwPronunciationScorer.cs
*   ├── PronunciationResult.cs
│  *├── PronunciationFeedback.cs
│  *└── ScoreCalibrator.cs
└── Recordi*g/
    └── MauiAudioRecorder.cs
``*


Keep all pronunciation logic independent of MAUI pages and view models.


Core Contracts

public sealed record Audi*Sample(
    float[] Samples,
    i*t SampleRate);

public*sealed*record FeatureSequence(
    IReadO*lyList<float[]> Frames,
    TimeSp*n Duration);

public interface IAu*ioPreprocessor
{
    AudioSample P*ocess(AudioSample input);
}

publi* interface IAudioFeatureExtractor
*
    FeatureSequence Extract(Audio*ample input);
}

public interface *SequenceAligner
{
    DtwAlignment*esult Align(
        FeatureSequen*e reference,
        FeatureSequen*e attempt);
}

public interface IP*onunciationScorer
{
    Pronunciat*onResult Score(
        AudioSampl* reference,
        AudioSample at*empt);
}


Suggested result model:

public sealed record*PronunciationResult(
    double Ov*rallScore,
    double AcousticScor*,
    double DurationScore,
    do*ble RhythmScore,
    Pronunciation*ating Rating,
    string Feedback,*    bool IsValid);

public enum Pr*nunciationRating
{
    Excellent,
*   Good,
    NearlyThere,
    TryA*ain,
    InvalidRecording
}


Scores should use the range 0.0 to 100.0.


Audio Preprocessing
Apply the same preprocessing to the reference and learner audio.
Required steps

1. Convert stereo to mono by averaging channels.
2. Resample to 16 kHz.
3. Remove any DC offset.
4. Identify speech using short-frame RMS energy.
5. Remove leading and trailing silence.
6. Retain a small amount of padding around detected speech.
7. Normalize amplitude.
8. Reject recordings that are silent, clipped or too short.
Silence trimming
Use short frames of approximately 20 to 30 milliseconds.
Derive the silence threshold relative to the recording's own noise and peak levels. Do not rely only on one fixed absolute threshold.
Retain approximately 50 to 100 milliseconds of padding before and after detected speech.
Do not remove internal pauses.
Normalization
Use peak normalization or RMS normalization consistently.
Do not compare absolute recording volume as part of the pronunciation score because it is strongly affected by microphone distance and device hardware.
Validation
Reject or warn about:

- No speech detected
- Recording shorter than the configured minimum
- Excessive clipping
- Extremely low signal level
- Learner recording substantially longer than the reference
- Multiple seconds of internal silence
Validation thresholds must be configurable.


MFCC Feature Extraction
Use NWaves to calculate MFCC feature frames.
Initial configuration:

- Sample rate: 16 kHz
- Frame duration: approximately 25 ms
- Hop duration: approximately 10 ms
- Window: Hamming
- MFCC coefficient count: 13
- Apply cepstral mean and variance normalization per recording
- Add delta coefficients if straightforward
- Do not use absolute frame energy as a dominant feature
The feature extractor must produce an ordered sequence of vectors suitable for DTW.
Keep the MFCC configuration in a dedicated options object:

public sealed class MfccOptions
{
    public int SampleRate { get; init; } = 16000;
    public double FrameDurationMilliseconds { get; init; } = 25;
    public double HopDurationMilliseconds { get; init; } = 10;
    public int CoefficientCount { get; init; } = 13;
    public bool IncludeDeltas { get; init; } = true;
}




Dynamic Time Warping
Implement Dynamic Time Warping directly in C#.
Do not add an external DTW package unless there is a clear technical reason.
Frame distance
Begin with Euclidean distance between normalized MFCC vectors:

private static double FrameDistance(
    ReadOnlySpan<float> left,
    ReadOnlySpan<float> right)
{
    if (left.Length != right.Length)
        throw new ArgumentException("Feature dimensions must match.");

    double sum = 0;

    for (var index = 0; index < left.Length; index++)
    {
        var difference = left[index] - right[index];
        sum += difference * difference;
    }

    return Math.Sqrt(sum);
}


Make the distance strategy replaceable so cosine distance can be tested later.
Constraints
Use a Sakoe-Chiba style alignment window.
Initial configuration:

- Permit approximately 25% timing variation.
- Prevent large sections of one recording mapping to a single frame.
- Normalize accumulated cost by alignment path length.
- Return diagnostic information, including path length and normalized cost.
Do not time-stretch the WAV before DTW. DTW performs the required temporal alignment in feature space.
Memory use
Use two matrix rows when calculating only the score.
A full alignment path may be retained for diagnostics and future visual feedback, but avoid unnecessary allocations on mobile.


Scoring
Calculate separate subscores before calculating the overall result.
Initial weighting:

Acoustic similarity: 75%
Duration similarity: 15%
Rhythm similarity:   10%


Initial formula:

OverallScore =
    AcousticScore * 0.75 +
    DurationScore * 0.15 +
    RhythmScore * 0.10


Pitch must not be included in the initial overall score. Different speakers can have very different pitch while pronouncing a word correctly.
Acoustic score
Convert normalized DTW cost into a bounded score between 0 and 100.
Do not assume the DTW distance is naturally a percentage.
Place distance-to-score conversion behind:

public interface IScoreCalibrator
{
    double ToAcousticScore(double normalizedDtwCost);
}


The initial conversion may use a provisional exponential or piecewise mapping, but its constants must be configurable and explicitly marked as uncalibrated.
Duration score
Compare trimmed speech durations.
Allow sensible differences in learner speed. Apply a gradual penalty rather than failing immediately when durations differ.
Rhythm score
For phrases and sentences, compare:

- Relative location of pauses
- Distribution of voiced and unvoiced sections
- Broad timing pattern
For very short words, set rhythm weight to zero and redistribute its weight to the acoustic score.


Feedback Bands
Use broad feedback bands rather than asserting that the score represents an objective pronunciation percentage.
Initial provisional bands:

85 to 100: Excellent
70 to 84:  Good
55 to 69:  Nearly there
0 to 54:   Try again


These values must be configurable and labelled as provisional until calibrated.
Possible feedback:

Excellent:
"Very close to the reference."

Good:
"Good pronunciation. Try once more for an even closer match."

Nearly there:
"Nearly there. Listen again and focus on the shape and timing of the word."

Try again:
"Listen to the reference again, then try saying the word more clearly."

Invalid recording:
"I could not hear the recording clearly. Please try again."


Avoid claims such as:

- "Your phonemes were correct."
- "Your accent is 90% accurate."
- "You pronounced this exactly like a native speaker."


Reference Audio Caching
Reference audio should be downloaded once and cached locally.
Cache using a stable key based on:

- Reference text
- Selected D'Sproochmaschinn voice
- Relevant synthesis settings
- Audio format version
Preprocess and cache the extracted reference MFCC sequence where practical. The learner audio must still be processed for every attempt.
The service should therefore support:

Task<PreparedReference> PrepareReferenceAsync(
    string referenceId,
    Stream audio,
    CancellationToken cancellationToken);


A prepared reference may contain:

public sealed record PreparedReference(
    string ReferenceId,
    AudioSample Audio,
    FeatureSequence Features);




UI Requirements
The exercise screen should include:

- Luxembourgish text
- Play-reference button
- Record/stop button
- Recording indicator
- Play-my-recording button
- Compare button, or automatic comparison after recording
- Overall rating
- Numeric score, optionally hidden during early calibration
- Simple feedback
- Try-again button
Do not display a detailed waveform comparison as proof of pronunciation correctness.
Processing should happen away from the UI thread and support cancellation.


Dependency Injection
Register services through MAUI dependency injection:

builder.Services.AddSingleton<IAudioPreprocessor, AudioPreprocessor>();
builder.Services.AddSingleton<IAudioFeatureExtractor, MfccFeatureExtractor>();
builder.Services.AddSingleton<ISequenceAligner, ConstrainedDtwAligner>();
builder.Services.AddSingleton<IScoreCalibrator, ScoreCalibrator>();
builder.Services.AddSingleton<IPronunciationScorer, MfccDtwPronunciationScorer>();


Configuration values should use strongly typed options rather than hardcoded constants.


Diagnostics
In debug builds, retain sufficient diagnostics to tune the algorithm:

Reference duration
Attempt duration
Detected speech boundaries
Clipping percentage
Reference frame count
Attempt frame count
Normalized DTW cost
Alignment path length
Acoustic score
Duration score
Rhythm score
Overall score
Processing duration


Do not log or upload raw learner audio by default.
If attempts are stored for progress tracking, keep them locally and provide a clear deletion mechanism.


Testing
Unit tests
Create tests for:

- Stereo-to-mono conversion
- Resampling
- Silence trimming
- Silent recording rejection
- Clipping detection
- MFCC dimensional consistency
- DTW identity comparison
- DTW handling of slower speech
- DTW handling of faster speech
- DTW symmetry expectations
- Score range clamping
- Very short recordings
- Empty feature sequences
- Cancellation
Test audio
Build a small local test set containing:

- Reference compared with itself
- Reference with added silence
- Reference at lower volume
- Reference at higher volume
- Reference played slightly faster
- Reference played slightly slower
- Reference with mild background noise
- Correct pronunciation from several speakers
- Deliberately incorrect pronunciation
- Unrelated spoken words
- Silence
- Clipped audio
Synthetic modifications are useful for engineering tests but must not replace testing with real speakers.


Calibration
Do not treat initial scores as production-quality pass or fail results.
Create a calibration dataset containing:

- Multiple acceptable speakers
- Multiple microphone environments
- Correct attempts
- Near-correct attempts
- Deliberately incorrect words
- Unrelated words
- Teacher or proficient-speaker judgements where available and consented
Use the results to tune:

- DTW window size
- MFCC configuration
- Distance-to-score mapping
- Subscore weights
- Feedback thresholds
- Validation limits
The target is not to make learners imitate the synthetic voice. Acceptable human speakers should receive broadly comparable results.


Definition of Done
Phase 1 is complete when:

- The feature works offline after reference audio has been cached.
- Recording and comparison work on a physical Android device.
- Both recordings are converted to the same internal format.
- Silence and volume differences do not dominate the result.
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

