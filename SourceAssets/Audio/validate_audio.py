#!/usr/bin/env python3
"""Validate generated CubeRift WAV structure and sample data without playback."""

from pathlib import Path
import wave

import numpy as np

ROOT = Path(__file__).resolve().parents[2]
AUDIO = ROOT / "Assets" / "Audio"
EXPECTED = 19


def main():
    files = sorted(AUDIO.glob("*.wav"))
    assert len(files) == EXPECTED, f"Expected {EXPECTED} WAV files, found {len(files)}"
    for path in files:
        with wave.open(str(path), "rb") as wav:
            channels = wav.getnchannels()
            rate = wav.getframerate()
            width = wav.getsampwidth()
            frames = wav.getnframes()
            raw = wav.readframes(frames)
        assert width == 2, f"{path.name}: expected 16-bit PCM"
        assert rate == 22050, f"{path.name}: unexpected sample rate {rate}"
        assert channels == (2 if path.name.startswith(("music_", "ambient_")) else 1)
        samples = np.frombuffer(raw, dtype="<i2").astype(np.float32) / 32768.0
        samples = samples.reshape(-1, channels)
        assert len(samples) > 0 and np.all(np.isfinite(samples)), path.name
        peak = float(np.max(np.abs(samples)))
        rms = float(np.sqrt(np.mean(samples ** 2)))
        assert 0.01 < peak <= 1.0 and rms > 0.001, f"{path.name}: silent or invalid data"
        boundary = float(np.max(np.abs(samples[0] - samples[-1])))
        print(f"{path.name:28s} {frames / rate:6.2f}s ch={channels} peak={peak:.3f} rms={rms:.3f} loop_edge={boundary:.3f}")
    print(f"Validated {len(files)} non-silent PCM WAV files; no decoding errors.")


if __name__ == "__main__":
    main()
