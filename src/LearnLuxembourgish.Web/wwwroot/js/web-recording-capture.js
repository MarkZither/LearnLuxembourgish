const sessions = new Map();
const targetSampleRate = 16000;

export async function getMicrophonePermissionState() {
    if (!isRecordingSupported() || !navigator.permissions?.query) {
        return "unavailable";
    }

    try {
        const permission = await navigator.permissions.query({ name: "microphone" });
        return permission.state;
    } catch {
        return "prompt";
    }
}

export async function requestMicrophonePermission() {
    if (!isRecordingSupported()) {
        return false;
    }

    try {
        const stream = await navigator.mediaDevices.getUserMedia({ audio: true });
        stopTracks(stream);
        return true;
    } catch {
        return false;
    }
}

export async function startRecording(sessionKey, maxDurationMilliseconds = 12000, maximumBytes = 2 * 1024 * 1024) {
    if (!isRecordingSupported()) {
        return false;
    }

    await disposeSession(sessionKey);

    const stream = await navigator.mediaDevices.getUserMedia({
        audio: {
            channelCount: 1,
            sampleRate: targetSampleRate,
            echoCancellation: true,
            noiseSuppression: true,
            autoGainControl: true
        }
    });

    try {
        const chunks = [];
        const options = selectRecorderOptions();
        const recorder = options ? new MediaRecorder(stream, options) : new MediaRecorder(stream);
        let resolveStopped;
        let rejectStopped;
        let capturedBytes = 0;
        let durationTimer;
        const stopped = new Promise((resolve, reject) => {
            resolveStopped = resolve;
            rejectStopped = reject;
        });

        recorder.addEventListener("dataavailable", event => {
            if (event.data?.size > 0) {
                chunks.push(event.data);
                capturedBytes += event.data.size;
                if (capturedBytes >= maximumBytes && recorder.state === "recording") {
                    recorder.stop();
                }
            }
        });
        recorder.addEventListener("stop", () => {
            clearTimeout(durationTimer);
            resolveStopped(chunks);
        }, { once: true });
        recorder.addEventListener("error", () => {
            clearTimeout(durationTimer);
            rejectStopped(new Error("MediaRecorder failed."));
        }, { once: true });

        sessions.set(sessionKey, { recorder, stream, stopped, durationTimer: null });
        recorder.start(250);
        durationTimer = setTimeout(() => {
            if (recorder.state === "recording") {
                recorder.stop();
            }
        }, maxDurationMilliseconds);
        sessions.get(sessionKey).durationTimer = durationTimer;
        return true;
    } catch (error) {
        stopTracks(stream);
        sessions.delete(sessionKey);
        throw error;
    }
}

export async function stopRecording(sessionKey) {
    const session = sessions.get(sessionKey);
    if (!session) {
        return null;
    }

    try {
        if (session.durationTimer) {
            clearTimeout(session.durationTimer);
        }

        if (session.recorder.state === "inactive") {
            const chunks = await session.stopped;
            const blob = new Blob(chunks, { type: session.recorder.mimeType || "audio/webm" });
            if (blob.size === 0) {
                return null;
            }

            return await convertBlobToPcm16Wav(blob);
        }

        session.recorder.stop();
        const chunks = await session.stopped;
        const blob = new Blob(chunks, { type: session.recorder.mimeType || "audio/webm" });
        if (blob.size === 0) {
            return null;
        }

        const wavBytes = await convertBlobToPcm16Wav(blob);
        return wavBytes;
    } finally {
        stopTracks(session.stream);
        sessions.delete(sessionKey);
    }
}

export function isRecording(sessionKey) {
    const session = sessions.get(sessionKey);
    return session?.recorder.state === "recording";
}

export async function disposeSession(sessionKey) {
    const session = sessions.get(sessionKey);
    if (!session) {
        return;
    }

    try {
        if (session.durationTimer) {
            clearTimeout(session.durationTimer);
        }

        if (session.recorder.state !== "inactive") {
            session.recorder.stop();
            await session.stopped.catch(() => {});
        }
    } finally {
        stopTracks(session.stream);
        sessions.delete(sessionKey);
    }
}

function isRecordingSupported() {
    return Boolean(
        navigator.mediaDevices?.getUserMedia
        && window.MediaRecorder
        && window.AudioContext
        && window.OfflineAudioContext
    );
}

function selectRecorderOptions() {
    const candidates = [
        "audio/webm;codecs=opus",
        "audio/ogg;codecs=opus",
        "audio/mp4"
    ];

    const mimeType = candidates.find(type => MediaRecorder.isTypeSupported(type));
    return mimeType ? { mimeType } : null;
}

function stopTracks(stream) {
    for (const track of stream.getTracks()) {
        track.stop();
    }
}

async function convertBlobToPcm16Wav(blob) {
    const audioContext = new AudioContext();
    let rendered;

    try {
        const decoded = await audioContext.decodeAudioData(await blob.arrayBuffer());
        const frameCount = Math.max(1, Math.ceil(decoded.duration * targetSampleRate));
        const offlineContext = new OfflineAudioContext(1, frameCount, targetSampleRate);
        const source = offlineContext.createBufferSource();
        source.buffer = decoded;
        source.connect(offlineContext.destination);
        source.start();
        rendered = await offlineContext.startRendering();
    } finally {
        await audioContext.close();
    }

    return encodePcm16Wav(rendered.getChannelData(0), targetSampleRate);
}

function encodePcm16Wav(samples, sampleRate) {
    const bytesPerSample = 2;
    const buffer = new ArrayBuffer(44 + samples.length * bytesPerSample);
    const view = new DataView(buffer);

    writeAscii(view, 0, "RIFF");
    view.setUint32(4, 36 + samples.length * bytesPerSample, true);
    writeAscii(view, 8, "WAVE");
    writeAscii(view, 12, "fmt ");
    view.setUint32(16, 16, true);
    view.setUint16(20, 1, true);
    view.setUint16(22, 1, true);
    view.setUint32(24, sampleRate, true);
    view.setUint32(28, sampleRate * bytesPerSample, true);
    view.setUint16(32, bytesPerSample, true);
    view.setUint16(34, 16, true);
    writeAscii(view, 36, "data");
    view.setUint32(40, samples.length * bytesPerSample, true);

    for (let index = 0; index < samples.length; index++) {
        const sample = Math.max(-1, Math.min(1, samples[index]));
        const pcm = sample < 0 ? sample * 0x8000 : sample * 0x7fff;
        view.setInt16(44 + index * bytesPerSample, pcm, true);
    }

    return new Uint8Array(buffer);
}

function writeAscii(view, offset, text) {
    for (let index = 0; index < text.length; index++) {
        view.setUint8(offset + index, text.charCodeAt(index));
    }
}
