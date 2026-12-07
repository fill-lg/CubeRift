#!/usr/bin/env python3
"""Generate CubeRift's original boss soundtrack and sound effects.

Only Python and numpy are required. Every sound is synthesized from oscillators
and seeded noise; no recordings, external samples, or audio libraries are used.
Run from any directory: python SourceAssets/Audio/generate_boss_audio.py
"""

from pathlib import Path
import math
import wave

import numpy as np

SAMPLE_RATE = 22050
ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / "Assets" / "Audio" / "Boss"
SEED = 6122026


def midi(note):
    return 440.0 * (2.0 ** ((note - 69.0) / 12.0))


def timebase(duration):
    return np.arange(int(round(duration * SAMPLE_RATE)), dtype=np.float64) / SAMPLE_RATE


def envelope(t, duration, attack=0.01, release=0.1):
    env = np.ones_like(t)
    if attack > 0:
        env *= np.sin(np.clip(t / attack, 0.0, 1.0) * np.pi / 2.0) ** 2
    if release > 0:
        env *= np.sin(np.clip((duration - t) / release, 0.0, 1.0) * np.pi / 2.0) ** 2
    return env


def equal_power_pan(pan):
    angle = (np.clip(pan, -1.0, 1.0) + 1.0) * np.pi / 4.0
    return math.cos(angle), math.sin(angle)


def add_periodic(track, start_seconds, signal, pan=0.0):
    """Place a sound in a loop, wrapping its tail across the boundary."""
    start = int(round(start_seconds * SAMPLE_RATE)) % len(track)
    indices = (start + np.arange(len(signal))) % len(track)
    left, right = equal_power_pan(pan)
    track[indices, 0] += signal * left
    track[indices, 1] += signal * right


def colored_noise(duration, rng, low_hz, high_hz):
    """FFT-shaped noise. An un-enveloped full-loop noise is exactly periodic."""
    count = int(round(duration * SAMPLE_RATE))
    frequencies = np.fft.rfftfreq(count, 1.0 / SAMPLE_RATE)
    spectrum = rng.standard_normal(len(frequencies)) + 1j * rng.standard_normal(len(frequencies))
    low = np.clip((frequencies - low_hz) / max(low_hz * 0.4, 1.0), 0.0, 1.0)
    high = np.clip((high_hz - frequencies) / max(high_hz * 0.35, 1.0), 0.0, 1.0)
    spectrum *= low * high
    spectrum[0] = 0.0
    signal = np.fft.irfft(spectrum, n=count)
    signal /= max(np.sqrt(np.mean(signal ** 2)), 1e-9)
    return signal.astype(np.float32)


def synth(freq, duration, timbre, amplitude=1.0):
    t = timebase(duration)
    phase = 2.0 * np.pi * freq * t
    if timbre == "boss_bass":
        signal = np.sin(phase) + 0.32 * np.sin(2 * phase) + 0.13 * np.sin(3 * phase)
        signal += 0.22 * np.sin(0.5 * phase)
        env = envelope(t, duration, 0.004, min(0.075, duration * 0.35))
        env *= 0.82 + 0.18 * np.exp(-9.0 * t)
    elif timbre == "drone":
        signal = np.sin(phase) + 0.24 * np.sin(2 * phase) + 0.09 * np.sin(3 * phase)
        signal += 0.18 * np.sin(2.0 * np.pi * freq * 1.003 * t + 0.6)
        env = envelope(t, duration, min(0.3, duration * 0.2), min(0.6, duration * 0.3))
    elif timbre == "pad":
        signal = np.sin(phase) + 0.28 * np.sin(2 * phase)
        signal += 0.38 * np.sin(2.0 * np.pi * freq * 1.004 * t + 0.4)
        signal += 0.32 * np.sin(2.0 * np.pi * freq * 0.996 * t + 1.1)
        env = envelope(t, duration, min(0.24, duration * 0.2), min(0.65, duration * 0.3))
    elif timbre == "stab":
        signal = sum(np.sin(h * phase) / h for h in range(1, 6))
        signal += 0.16 * np.sin(2.0 * np.pi * freq * 1.008 * t)
        env = envelope(t, duration, 0.008, min(0.16, duration * 0.45))
        env *= np.exp(-1.8 * t / max(duration, 0.05))
    elif timbre == "metal":
        signal = np.sin(phase) * np.exp(-3.5 * t / duration)
        signal += 0.45 * np.sin(1.414 * phase + 0.2) * np.exp(-5.0 * t / duration)
        signal += 0.24 * np.sin(2.17 * phase + 0.7) * np.exp(-6.5 * t / duration)
        signal += 0.12 * np.sin(3.91 * phase) * np.exp(-8.0 * t / duration)
        env = envelope(t, duration, 0.003, min(0.14, duration * 0.3))
    elif timbre == "bell":
        signal = np.sin(phase) * np.exp(-2.7 * t / duration)
        signal += 0.38 * np.sin(2.01 * phase) * np.exp(-4.2 * t / duration)
        signal += 0.17 * np.sin(3.98 * phase) * np.exp(-5.8 * t / duration)
        env = envelope(t, duration, 0.004, min(0.2, duration * 0.3))
    else:
        signal = np.sin(phase)
        env = envelope(t, duration)
    return (signal * env * amplitude).astype(np.float32)


def sweep(start_hz, end_hz, duration, decay=0.0, amplitude=1.0):
    """Exponential frequency sweep with exactly integrated phase."""
    t = timebase(duration)
    ratio = max(end_hz / start_hz, 1e-6)
    if abs(math.log(ratio)) < 1e-6:
        cycles = start_hz * t
    else:
        rate = math.log(ratio) / duration
        cycles = start_hz * (np.exp(rate * t) - 1.0) / rate
    signal = np.sin(2.0 * np.pi * cycles)
    if decay > 0:
        signal *= np.exp(-decay * t)
    return (signal * amplitude).astype(np.float32)


def kick():
    duration = 0.34
    t = timebase(duration)
    # A fast pitch drop gives the attack weight without a full-scale transient.
    tau = 0.025
    cycles = 43.0 * t + (112.0 - 43.0) * tau * (1.0 - np.exp(-t / tau))
    body = np.sin(2.0 * np.pi * cycles) * np.exp(-10.5 * t)
    body += 0.25 * np.sin(2.0 * np.pi * 43.0 * t) * np.exp(-7.0 * t)
    return (body * envelope(t, duration, 0.002, 0.07) * 0.44).astype(np.float32)


def snare(rng):
    duration = 0.22
    t = timebase(duration)
    noise = colored_noise(duration, rng, 240, 5900) * np.exp(-18 * t)
    body = np.sin(2.0 * np.pi * 174 * t) * np.exp(-23 * t)
    signal = 0.14 * noise + 0.15 * body
    return (signal * envelope(t, duration, 0.002, 0.045)).astype(np.float32)


def tick(rng, pan_variant=0):
    duration = 0.075 + 0.012 * pan_variant
    t = timebase(duration)
    noise = colored_noise(duration, rng, 3200, 9000) * np.exp(-48 * t)
    metal = np.sin(2.0 * np.pi * (4100 + 350 * pan_variant) * t) * np.exp(-55 * t)
    return ((0.052 * noise + 0.018 * metal) * envelope(t, duration, 0.001, 0.025)).astype(np.float32)


def music_boss():
    """Forty seconds, 120 BPM: syncopated 3+3+2 bass and E-Phrygian harmony."""
    bpm = 120.0
    beat = 60.0 / bpm
    bars = 20
    duration = bars * 4 * beat
    count = int(round(duration * SAMPLE_RATE))
    track = np.zeros((count, 2), dtype=np.float64)
    rng = np.random.default_rng(SEED + 10)

    # Two bars per harmony. The final dominant resolves across the loop seam.
    harmonies = [
        (40, (52, 55, 59, 64)),       # E minor
        (41, (53, 57, 60, 64)),       # F major 7, Phrygian colour
        (40, (52, 55, 59, 62)),       # E minor 7
        (36, (48, 52, 55, 59)),       # C major 7
        (38, (50, 53, 57, 60)),       # D minor 7
        (41, (53, 57, 60, 65)),       # F major
        (36, (48, 52, 55, 60)),       # C major
        (35, (51, 54, 57, 60)),       # B7
        (40, (52, 55, 59, 64)),       # E minor
        (35, (51, 54, 57, 62)),       # B7, loops back to E minor
    ]
    intensities = (0.80, 0.84, 0.88, 0.92, 0.97, 1.00, 0.88, 0.92, 0.96, 1.00,
                   0.86, 0.90, 0.94, 0.98, 1.00, 1.00, 0.92, 0.96, 1.00, 1.00)

    for section, (root, chord) in enumerate(harmonies):
        start = section * 8 * beat
        add_periodic(track, start, synth(midi(root - 12), 7.75 * beat, "drone", 0.048), -0.05)
        for i, note in enumerate(chord):
            add_periodic(track, start, synth(midi(note), 8.35 * beat, "pad", 0.027),
                         (i - 1.5) * 0.38)

    for bar in range(bars):
        root, chord = harmonies[bar // 2]
        start = bar * 4 * beat
        intensity = intensities[bar]

        # Eighth-note cells are grouped 3+3+2; accents stay recognizable under combat.
        cell = (0, 0, 7, 0, 12, 0, 1, 7)
        for step in range(8):
            accent = 1.22 if step in (0, 3, 6) else 0.82
            note = root + cell[step]
            signal = synth(midi(note), 0.43 * beat, "boss_bass", 0.072 * intensity * accent)
            add_periodic(track, start + step * 0.5 * beat, signal, -0.06)

        for hit, strength in ((0.0, 1.0), (1.5, 0.86), (3.0, 0.94)):
            add_periodic(track, start + hit * beat, kick() * intensity * strength, 0.0)
        if bar % 4 == 3:
            add_periodic(track, start + 3.75 * beat, kick() * 0.52, 0.0)

        add_periodic(track, start + beat, snare(rng) * intensity, 0.12)
        add_periodic(track, start + 2.5 * beat, snare(rng) * intensity * 0.82, -0.12)
        for step in (1, 3, 5, 7):
            add_periodic(track, start + step * 0.5 * beat, tick(rng, step % 3),
                         -0.58 if step in (1, 5) else 0.58)
        if bar % 2:
            add_periodic(track, start + 2.75 * beat, tick(rng, 2) * 0.75, 0.35)

        # Short chord stabs answer the bass rather than copying the other dimensions.
        for hit in ((0.75, 2.75) if bar % 2 == 0 else (1.75,)):
            for i, note in enumerate(chord[1:]):
                stab = synth(midi(note + 12), 0.55 * beat, "stab", 0.018 * intensity)
                add_periodic(track, start + hit * beat, stab, (i - 1) * 0.48)

        # A metallic two-note emblem recurs with changing chord tones.
        emblem_notes = (chord[2] + 12, chord[1] + 12)
        for hit, note in zip((0.75, 3.25), emblem_notes):
            metal = synth(midi(note), 0.9 * beat, "metal", 0.035 * intensity)
            add_periodic(track, start + hit * beat, metal, 0.55 if hit < 1 else -0.55)

        if bar % 4 == 3:
            for j in range(3):
                tom = sweep(155 - j * 22, 82 - j * 8, 0.19, decay=18, amplitude=0.095)
                tom *= envelope(timebase(0.19), 0.19, 0.002, 0.05)
                add_periodic(track, start + (3.25 + j * 0.25) * beat, tom, -0.35 + j * 0.35)

    # Periodic FFT noise is continuous at the boundary; modulation uses integer cycles.
    t = np.arange(count, dtype=np.float64) / SAMPLE_RATE
    for channel in range(2):
        rumble = colored_noise(duration, rng, 28, 230)
        air = colored_noise(duration, rng, 950, 5200)
        rumble_mod = 0.68 + 0.20 * np.sin(2 * np.pi * 8 * t / duration + channel * 0.8)
        air_mod = 0.45 + 0.30 * np.sin(2 * np.pi * 20 * t / duration + channel) ** 2
        track[:, channel] += 0.026 * rumble * rumble_mod + 0.008 * air * air_mod

    # Remove DC without fading the loop edges; wrapped tails remain continuous.
    track -= np.mean(track, axis=0, keepdims=True)
    track = np.tanh(track * 1.18)
    # Match the established music's moderate loudness while retaining transient headroom.
    rms = float(np.sqrt(np.mean(track ** 2)))
    track *= 0.205 / max(rms, 1e-9)
    peak = float(np.max(np.abs(track)))
    if peak > 0.86:
        track = np.tanh(track * (1.15 / 0.86))
        track *= 0.86 / max(float(np.max(np.abs(track))), 1e-9)
    # Nonlinear soft limiting can reintroduce a tiny DC component; remove it last.
    track -= np.mean(track, axis=0, keepdims=True)
    track *= 0.86 / max(float(np.max(np.abs(track))), 1e-9)
    return track.astype(np.float32)


def add_mono(destination, start_seconds, signal):
    start = int(round(start_seconds * SAMPLE_RATE))
    end = min(len(destination), start + len(signal))
    if start < len(destination):
        destination[start:end] += signal[:end - start]


def sfx_boss_phase(rng):
    duration = 0.92
    result = np.zeros(int(round(duration * SAMPLE_RATE)), dtype=np.float64)
    # Three rising, widely spaced tones read clearly even under the music loop.
    for start, note, amp in ((0.0, 76, 0.26), (0.13, 82, 0.24), (0.27, 88, 0.25)):
        add_mono(result, start, synth(midi(note), 0.42, "metal", amp))
    rise = sweep(210, 1260, 0.56, amplitude=0.18)
    rise *= envelope(timebase(0.56), 0.56, 0.025, 0.16)
    add_mono(result, 0.04, rise)
    air = colored_noise(0.58, rng, 500, 7200)
    air *= envelope(timebase(0.58), 0.58, 0.04, 0.2) * 0.07
    add_mono(result, 0.02, air)
    add_mono(result, 0.57, synth(midi(88), 0.31, "bell", 0.15))
    return result


def sfx_boss_slam(rng):
    duration = 1.12
    result = np.zeros(int(round(duration * SAMPLE_RATE)), dtype=np.float64)
    drop = sweep(126, 36, 0.74, decay=5.2, amplitude=0.68)
    drop *= envelope(timebase(0.74), 0.74, 0.002, 0.22)
    add_mono(result, 0.0, drop)
    t = timebase(0.92)
    sub = np.sin(2 * np.pi * 43 * t) * np.exp(-4.8 * t) * 0.42
    sub *= envelope(t, 0.92, 0.003, 0.3)
    add_mono(result, 0.018, sub)
    impact = colored_noise(0.48, rng, 45, 2600)
    impact *= np.exp(-11 * timebase(0.48)) * 0.38
    impact *= envelope(timebase(0.48), 0.48, 0.002, 0.12)
    add_mono(result, 0.0, impact)
    crack = colored_noise(0.13, rng, 1400, 8200)
    crack *= np.exp(-32 * timebase(0.13)) * 0.12
    crack *= envelope(timebase(0.13), 0.13, 0.001, 0.04)
    add_mono(result, 0.0, crack)
    rubble = colored_noise(0.58, rng, 70, 1200)
    rubble *= np.exp(-5 * timebase(0.58)) * 0.12
    rubble *= envelope(timebase(0.58), 0.58, 0.01, 0.24)
    add_mono(result, 0.19, rubble)
    return result


def sfx_boss_volley(rng):
    duration = 0.94
    result = np.zeros(int(round(duration * SAMPLE_RATE)), dtype=np.float64)
    for i, note in enumerate((76, 79, 82, 85, 88)):
        start = i * 0.062
        shot = sweep(midi(note - 12), midi(note + 12), 0.37, decay=3.0, amplitude=0.17)
        shot += 0.055 * np.sin(2 * np.pi * midi(note) * timebase(0.37))
        shot *= envelope(timebase(0.37), 0.37, 0.008, 0.13)
        add_mono(result, start, shot)
        add_mono(result, start + 0.025, synth(midi(note), 0.29, "metal", 0.07))
    magic = colored_noise(0.68, rng, 650, 7600)
    magic *= envelope(timebase(0.68), 0.68, 0.02, 0.25) * 0.11
    add_mono(result, 0.04, magic)
    add_mono(result, 0.36, sweep(420, 1700, 0.48, decay=2.2, amplitude=0.12)
             * envelope(timebase(0.48), 0.48, 0.02, 0.2))
    return result


def sfx_boss_death(rng):
    duration = 3.2
    result = np.zeros(int(round(duration * SAMPLE_RATE)), dtype=np.float64)
    # The boss collapses through a falling minor sonority.
    fall = sweep(190, 32, 1.12, decay=2.8, amplitude=0.48)
    fall *= envelope(timebase(1.12), 1.12, 0.003, 0.36)
    add_mono(result, 0.0, fall)
    add_mono(result, 0.0, synth(midi(40), 1.15, "stab", 0.22))
    add_mono(result, 0.08, synth(midi(46), 1.0, "metal", 0.16))
    collapse = colored_noise(1.22, rng, 45, 3900)
    collapse *= np.exp(-3.8 * timebase(1.22)) * 0.25
    collapse *= envelope(timebase(1.22), 1.22, 0.003, 0.34)
    add_mono(result, 0.0, collapse)

    # A restrained E-major resolution supplies the victory accent, not a separate fanfare.
    for note in (52, 56, 59, 64):
        add_mono(result, 1.02, synth(midi(note), 1.92, "pad", 0.12))
    for start, note in ((1.12, 64), (1.34, 68), (1.56, 71), (1.82, 76)):
        add_mono(result, start, synth(midi(note), 1.12, "bell", 0.21))
    add_mono(result, 2.02, synth(midi(83), 0.94, "bell", 0.12))
    shimmer = colored_noise(1.48, rng, 1500, 7800)
    shimmer *= envelope(timebase(1.48), 1.48, 0.24, 0.65) * 0.035
    add_mono(result, 1.18, shimmer)
    return result


def finish_sfx(samples, peak=0.82):
    samples = np.asarray(samples, dtype=np.float64)
    samples -= np.mean(samples)
    fade_in = min(int(0.008 * SAMPLE_RATE), len(samples) // 4)
    fade_out = min(int(0.035 * SAMPLE_RATE), len(samples) // 4)
    samples[:fade_in] *= np.sin(np.linspace(0, np.pi / 2, fade_in)) ** 2
    samples[-fade_out:] *= np.sin(np.linspace(np.pi / 2, 0, fade_out)) ** 2
    samples -= np.mean(samples)
    # Re-apply short endpoint fades after the final DC correction.
    samples[:32] *= np.linspace(0.0, 1.0, 32)
    samples[-64:] *= np.linspace(1.0, 0.0, 64)
    samples = np.tanh(samples * 1.12)
    samples *= peak / max(float(np.max(np.abs(samples))), 1e-9)
    return samples.astype(np.float32)


def write_wav(name, samples):
    path = OUTPUT / f"{name}.wav"
    samples = np.asarray(samples)
    if samples.ndim == 1:
        samples = samples[:, None]
    pcm = (np.clip(samples, -1.0, 1.0) * 32767.0).astype("<i2")
    with wave.open(str(path), "wb") as wav:
        wav.setnchannels(samples.shape[1])
        wav.setsampwidth(2)
        wav.setframerate(SAMPLE_RATE)
        wav.writeframes(pcm.tobytes())
    return path, len(samples) / SAMPLE_RATE


def main():
    OUTPUT.mkdir(parents=True, exist_ok=True)
    sounds = {"music_boss": music_boss()}
    rng = np.random.default_rng(SEED + 100)
    sounds["boss_phase"] = finish_sfx(sfx_boss_phase(rng), 0.80)
    sounds["boss_slam"] = finish_sfx(sfx_boss_slam(rng), 0.86)
    sounds["boss_volley"] = finish_sfx(sfx_boss_volley(rng), 0.80)
    sounds["boss_death"] = finish_sfx(sfx_boss_death(rng), 0.84)
    for name, samples in sounds.items():
        path, seconds = write_wav(name, samples)
        channels = 1 if samples.ndim == 1 else samples.shape[1]
        peak = float(np.max(np.abs(samples)))
        rms = float(np.sqrt(np.mean(samples ** 2)))
        print(f"generated {name}.wav: {seconds:.2f}s, {channels}ch, "
              f"peak={peak:.3f}, rms={rms:.3f}, {path.stat().st_size} bytes")
    print(f"Wrote {len(sounds)} original clips to {OUTPUT}")


if __name__ == "__main__":
    main()
