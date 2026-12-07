#!/usr/bin/env python3
"""Validate the generated boss WAV files numerically, without audio playback."""

from pathlib import Path
import math
import wave

import numpy as np

ROOT = Path(__file__).resolve().parents[2]
AUDIO = ROOT / "Assets" / "Audio" / "Boss"
EXPECTED = {
    "music_boss.wav": {"channels": 2, "duration": (35.0, 50.0), "rms": (0.14, 0.27)},
    "boss_phase.wav": {"channels": 1, "duration": (0.6, 1.3), "rms": (0.03, 0.36)},
    "boss_slam.wav": {"channels": 1, "duration": (0.8, 1.5), "rms": (0.03, 0.36)},
    "boss_volley.wav": {"channels": 1, "duration": (0.65, 1.3), "rms": (0.03, 0.36)},
    "boss_death.wav": {"channels": 1, "duration": (2.5, 3.8), "rms": (0.02, 0.30)},
}
SAMPLE_RATE = 22050


def validate(path, rules):
    with wave.open(str(path), "rb") as wav:
        channels = wav.getnchannels()
        rate = wav.getframerate()
        width = wav.getsampwidth()
        frames = wav.getnframes()
        compression = wav.getcomptype()
        raw = wav.readframes(frames)

    assert compression == "NONE", f"{path.name}: expected uncompressed PCM, got {compression}"
    assert width == 2, f"{path.name}: expected 16-bit PCM, got {width * 8}-bit"
    assert rate == SAMPLE_RATE, f"{path.name}: expected {SAMPLE_RATE} Hz, got {rate}"
    assert channels == rules["channels"], f"{path.name}: expected {rules['channels']} channels, got {channels}"
    assert len(raw) == frames * channels * width, f"{path.name}: truncated PCM payload"

    codes = np.frombuffer(raw, dtype="<i2").reshape(-1, channels)
    samples = codes.astype(np.float64) / 32768.0
    assert len(samples) > 0 and np.all(np.isfinite(samples)), f"{path.name}: empty or invalid data"
    duration = frames / rate
    low, high = rules["duration"]
    assert low <= duration <= high, f"{path.name}: duration {duration:.3f}s outside {low}..{high}s"
    if path.name == "music_boss.wav":
        assert abs(duration - 40.0) < 1.0 / rate, f"{path.name}: generator should produce exactly 40 seconds"

    peak = float(np.max(np.abs(samples)))
    rms = float(np.sqrt(np.mean(samples ** 2)))
    dc = float(np.max(np.abs(np.mean(samples, axis=0))))
    max_code = int(np.max(np.abs(codes.astype(np.int32))))
    assert 0.02 < peak <= 0.90, f"{path.name}: sample peak {peak:.4f} outside safe range"
    assert max_code < 32767, f"{path.name}: full-scale PCM code indicates possible clipping"
    assert dc <= 0.002, f"{path.name}: DC offset {dc:.6f} exceeds tolerance"
    rms_low, rms_high = rules["rms"]
    assert rms_low <= rms <= rms_high, f"{path.name}: RMS {rms:.4f} outside {rms_low}..{rms_high}"

    if channels == 2:
        # The seam must be comparable to ordinary adjacent-sample changes, not a step.
        boundary = float(np.max(np.abs(samples[0] - samples[-1])))
        adjacent = np.abs(np.diff(samples, axis=0))
        derivative_p99 = float(np.percentile(adjacent, 99.0))
        seam_ratio = boundary / max(derivative_p99, 1e-9)
        assert boundary <= 0.075, f"{path.name}: loop edge step {boundary:.4f} is too large"
        assert seam_ratio <= 4.0, f"{path.name}: loop edge is {seam_ratio:.2f}x the p99 sample step"
    else:
        # One-shots begin and end at digital zero to avoid playback clicks.
        boundary = 0.0
        derivative_p99 = 0.0
        seam_ratio = 0.0
        endpoints = float(np.max(np.abs(samples[[0, -1]])))
        assert endpoints <= 1.0 / 32768.0, f"{path.name}: non-zero one-shot endpoint {endpoints:.6f}"

    return {
        "duration": duration,
        "channels": channels,
        "rate": rate,
        "bytes": path.stat().st_size,
        "peak": peak,
        "peak_dbfs": 20.0 * math.log10(max(peak, 1e-12)),
        "rms": rms,
        "dc": dc,
        "loop_edge": boundary,
        "step_p99": derivative_p99,
        "seam_ratio": seam_ratio,
    }


def main():
    files = sorted(AUDIO.glob("*.wav"))
    found = {path.name for path in files}
    assert found == set(EXPECTED), f"Expected exactly {sorted(EXPECTED)}, found {sorted(found)}"
    total_bytes = 0
    for path in files:
        stats = validate(path, EXPECTED[path.name])
        total_bytes += stats["bytes"]
        print(f"{path.name:16s} {stats['duration']:6.2f}s ch={stats['channels']} "
              f"rate={stats['rate']} size={stats['bytes']:7d}B "
              f"peak={stats['peak']:.3f} ({stats['peak_dbfs']:6.2f} dBFS) "
              f"rms={stats['rms']:.3f} dc={stats['dc']:.6f}")
        if stats["channels"] == 2:
            print(f"{'':16s} loop_edge={stats['loop_edge']:.5f} "
                  f"adjacent_p99={stats['step_p99']:.5f} seam_ratio={stats['seam_ratio']:.2f}")
    print(f"Validated {len(files)} boss clips, {total_bytes} bytes total: PCM format, levels, "
          "DC, one-shot endpoints and music loop seam passed.")


if __name__ == "__main__":
    main()
