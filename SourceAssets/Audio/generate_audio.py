#!/usr/bin/env python3
"""Generate CubeRift's original procedural soundtrack and sound effects.

Requires only Python and numpy. No samples, external audio, or ffmpeg are used.
Run from any directory: python SourceAssets/Audio/generate_audio.py
"""

from pathlib import Path
import json
import wave

import numpy as np

SAMPLE_RATE = 22050
ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / "Assets" / "Audio"
SEED = 6042026


def midi(note):
    return 440.0 * (2.0 ** ((note - 69.0) / 12.0))


def equal_power_pan(pan):
    angle = (np.clip(pan, -1.0, 1.0) + 1.0) * np.pi / 4.0
    return np.cos(angle), np.sin(angle)


def add_periodic(track, start_seconds, signal, pan=0.0):
    """Add a mono signal, wrapping its tail into the loop start."""
    start = int(round(start_seconds * SAMPLE_RATE)) % len(track)
    indices = (start + np.arange(len(signal))) % len(track)
    left, right = equal_power_pan(pan)
    track[indices, 0] += signal * left
    track[indices, 1] += signal * right


def envelope(t, duration, attack=0.02, release=0.12):
    env = np.ones_like(t)
    if attack > 0:
        env *= np.sin(np.clip(t / attack, 0.0, 1.0) * np.pi / 2.0) ** 2
    if release > 0:
        env *= np.sin(np.clip((duration - t) / release, 0.0, 1.0) * np.pi / 2.0) ** 2
    return env


def tone(freq, duration, timbre="pluck", amplitude=1.0):
    t = np.arange(int(round(duration * SAMPLE_RATE)), dtype=np.float64) / SAMPLE_RATE
    phase = 2.0 * np.pi * freq * t
    if timbre == "pluck":
        signal = np.sin(phase) + 0.34 * np.sin(2 * phase) + 0.13 * np.sin(3 * phase)
        env = (1.0 - np.exp(-70.0 * t)) * np.exp(-3.2 * t / max(duration, 0.05))
        env *= envelope(t, duration, 0.004, min(0.09, duration * 0.3))
    elif timbre == "flute":
        vibrato = 0.003 * np.sin(2.0 * np.pi * 5.0 * t)
        signal = np.sin(phase + vibrato) + 0.18 * np.sin(2 * phase) + 0.05 * np.sin(3 * phase)
        env = envelope(t, duration, 0.07, 0.16) * (0.9 + 0.1 * np.sin(np.pi * t / duration))
    elif timbre == "pad":
        signal = (
            np.sin(phase)
            + 0.45 * np.sin(2.0 * np.pi * freq * 1.002 * t + 0.4)
            + 0.28 * np.sin(2.0 * np.pi * freq * 0.998 * t + 1.2)
            + 0.12 * np.sin(2 * phase)
        )
        env = envelope(t, duration, min(0.8, duration * 0.25), min(1.0, duration * 0.3))
    elif timbre == "bass":
        signal = np.sin(phase) + 0.28 * np.sin(2 * phase) + 0.12 * np.sin(3 * phase)
        env = envelope(t, duration, 0.015, 0.12) * np.exp(-0.7 * t / max(duration, 0.05))
    elif timbre == "dark":
        signal = sum((1.0 / harmonic) * np.sin(harmonic * phase) for harmonic in range(1, 7))
        signal += 0.25 * np.sin(2.0 * np.pi * freq * 1.007 * t)
        env = envelope(t, duration, 0.08, 0.25)
    elif timbre == "bell":
        signal = (
            np.sin(phase) * np.exp(-2.8 * t / duration)
            + 0.42 * np.sin(2.01 * phase) * np.exp(-4.5 * t / duration)
            + 0.2 * np.sin(3.98 * phase) * np.exp(-6.0 * t / duration)
        )
        env = envelope(t, duration, 0.004, min(0.18, duration * 0.3))
    elif timbre == "glass":
        signal = np.sin(phase) + 0.3 * np.sin(2.005 * phase) + 0.12 * np.sin(4.01 * phase)
        env = envelope(t, duration, 0.16, min(0.7, duration * 0.35))
        env *= 0.8 + 0.2 * np.sin(2.0 * np.pi * 0.5 * t) ** 2
    else:
        signal = np.sin(phase)
        env = envelope(t, duration)
    return (signal * env * amplitude).astype(np.float32)


def noise(duration, rng, decay=0.0):
    count = int(round(duration * SAMPLE_RATE))
    t = np.arange(count, dtype=np.float64) / SAMPLE_RATE
    signal = rng.standard_normal(count)
    if decay > 0:
        signal *= np.exp(-decay * t)
    return signal.astype(np.float32)


def colored_noise(duration, rng, low_hz, high_hz):
    count = int(round(duration * SAMPLE_RATE))
    frequencies = np.fft.rfftfreq(count, 1.0 / SAMPLE_RATE)
    spectrum = rng.standard_normal(len(frequencies)) + 1j * rng.standard_normal(len(frequencies))
    low = np.clip((frequencies - low_hz) / max(low_hz * 0.35, 1.0), 0.0, 1.0)
    high = np.clip((high_hz - frequencies) / max(high_hz * 0.35, 1.0), 0.0, 1.0)
    spectrum *= low * high
    signal = np.fft.irfft(spectrum, n=count)
    signal /= max(np.max(np.abs(signal)), 1e-9)
    return signal.astype(np.float32)


def finish(track, peak=0.88, loop_fade=0.12):
    track = np.asarray(track, dtype=np.float64)
    # Crossfade the tail into the head, then remove the duplicated head. The
    # resulting boundary joins two originally adjacent samples without a click.
    fade = min(int(loop_fade * SAMPLE_RATE), len(track) // 4)
    if fade > 0:
        alpha = np.sin(np.linspace(0.0, np.pi / 2.0, fade)) ** 2
        looped = track[fade:].copy()
        looped[-fade:] = track[-fade:] * (1.0 - alpha[:, None]) + track[:fade] * alpha[:, None]
        track = looped
    track -= np.mean(track, axis=0, keepdims=True)
    track = np.tanh(track * 1.15)
    track *= peak / max(np.max(np.abs(track)), 1e-9)
    return track.astype(np.float32)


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
    return {
        "file": path.name,
        "seconds": round(len(samples) / SAMPLE_RATE, 3),
        "channels": samples.shape[1],
        "sample_rate": SAMPLE_RATE,
    }


def music_overworld():
    bpm, beats = 100.0, 32
    beat = 60.0 / bpm
    duration = beats * beat
    track = np.zeros((int(duration * SAMPLE_RATE), 2), dtype=np.float32)
    chords = [(50, 54, 57), (55, 59, 62), (47, 50, 54), (45, 49, 52),
              (50, 54, 57), (55, 59, 62), (45, 49, 52), (50, 54, 57)]
    for bar, chord in enumerate(chords):
        start = bar * 4 * beat
        for i, note in enumerate(chord):
            add_periodic(track, start, tone(midi(note + 12), 4.7 * beat, "pad", 0.055), (i - 1) * 0.35)
        add_periodic(track, start, tone(midi(chord[0] - 12), 3.6 * beat, "bass", 0.16), -0.08)
        arpeggio = (chord[0] + 12, chord[1] + 12, chord[2] + 12, chord[1] + 12,
                    chord[0] + 24, chord[2] + 12, chord[1] + 12, chord[2] + 12)
        for step, note in enumerate(arpeggio):
            add_periodic(track, start + step * beat / 2, tone(midi(note), beat * 0.85, "pluck", 0.105),
                         -0.35 + 0.7 * (step % 4) / 3)
    melody = (74, 76, 78, 76, 79, 78, 76, 74, 71, 74, 78, 76, 73, 76, 81, 78,
              74, 76, 78, 81, 79, 78, 76, 74, 76, 78, 81, 76, 73, 76, 78, 74)
    for step, note in enumerate(melody):
        add_periodic(track, step * beat, tone(midi(note), beat * 0.82, "flute", 0.07), 0.18)
    return finish(track)


def music_nether():
    bpm, beats = 80.0, 32
    beat = 60.0 / bpm
    duration = beats * beat
    track = np.zeros((int(duration * SAMPLE_RATE), 2), dtype=np.float32)
    chords = [(50, 53, 57), (46, 50, 53), (43, 46, 50), (45, 49, 52),
              (50, 53, 57), (46, 50, 53), (43, 46, 50), (45, 49, 53)]
    for bar, chord in enumerate(chords):
        start = bar * 4 * beat
        add_periodic(track, start, tone(midi(chord[0] - 12), 4.4 * beat, "dark", 0.075), -0.12)
        for i, note in enumerate(chord[1:]):
            add_periodic(track, start, tone(midi(note), 4.4 * beat, "dark", 0.025), 0.25 - i * 0.5)
        for step in range(8):
            note = chord[0] - 12 if step % 4 != 3 else chord[0] - 5
            add_periodic(track, start + step * beat / 2, tone(midi(note), beat * 0.42, "bass", 0.13), 0.0)
        bell_note = chord[2] + 24 if bar % 2 == 0 else chord[1] + 24
        add_periodic(track, start + 2.5 * beat, tone(midi(bell_note), 2.2 * beat, "bell", 0.065),
                     -0.55 if bar % 2 == 0 else 0.55)
    rng = np.random.default_rng(SEED + 20)
    for step in range(0, 64, 4):
        hit = noise(0.12, rng, decay=38.0) * 0.07
        add_periodic(track, step * beat / 2, hit, 0.15 if step % 8 else -0.15)
    return finish(track, 0.86)


def music_end():
    bpm, beats = 60.0, 32
    beat = 60.0 / bpm
    duration = beats * beat
    track = np.zeros((int(duration * SAMPLE_RATE), 2), dtype=np.float32)
    chords = [(52, 55, 59, 62), (48, 52, 55, 59), (45, 48, 52, 55), (47, 50, 54, 57),
              (52, 55, 59, 66), (48, 52, 55, 62), (45, 48, 52, 59), (47, 54, 57, 62)]
    for bar, chord in enumerate(chords):
        start = bar * 4 * beat
        for i, note in enumerate(chord):
            add_periodic(track, start, tone(midi(note + 12), 5.2 * beat, "glass", 0.032), (i - 1.5) * 0.35)
        add_periodic(track, start, tone(midi(chord[0] - 12), 4.6 * beat, "pad", 0.045), 0.0)
        for step, offset in enumerate((0.5, 2.75)):
            note = chord[(bar + step + 1) % len(chord)] + 24
            add_periodic(track, start + offset * beat, tone(midi(note), 2.6 * beat, "bell", 0.047),
                         -0.65 if (bar + step) % 2 else 0.65)
    return finish(track, 0.84)


def ambient_overworld():
    duration = 16.0
    count = int(duration * SAMPLE_RATE)
    rng = np.random.default_rng(SEED + 100)
    t = np.arange(count) / SAMPLE_RATE
    track = np.zeros((count, 2), dtype=np.float32)
    for channel in range(2):
        wind = colored_noise(duration, rng, 90, 1500)
        leaves = colored_noise(duration, rng, 1300, 6200)
        modulation = 0.55 + 0.25 * np.sin(2 * np.pi * 2 * t / duration + channel) + 0.12 * np.sin(2 * np.pi * 5 * t / duration)
        track[:, channel] = 0.22 * wind * modulation + 0.045 * leaves * (0.5 + 0.5 * np.sin(2 * np.pi * 3 * t / duration + channel) ** 2)
    for i, start in enumerate((1.1, 1.45, 5.7, 10.2, 10.55, 13.4)):
        chirp_t = np.arange(int(0.24 * SAMPLE_RATE)) / SAMPLE_RATE
        chirp = np.sin(2 * np.pi * (1800 * chirp_t + 1450 * chirp_t ** 2))
        chirp *= envelope(chirp_t, 0.24, 0.025, 0.1) * 0.055
        add_periodic(track, start, chirp, -0.65 + (i % 3) * 0.65)
    return finish(track, 0.56)


def ambient_nether():
    duration = 16.0
    count = int(duration * SAMPLE_RATE)
    rng = np.random.default_rng(SEED + 200)
    t = np.arange(count) / SAMPLE_RATE
    track = np.zeros((count, 2), dtype=np.float32)
    for channel in range(2):
        rumble = colored_noise(duration, rng, 24, 210)
        fire = colored_noise(duration, rng, 450, 4200)
        track[:, channel] = 0.38 * rumble * (0.72 + 0.2 * np.sin(2 * np.pi * 2 * t / duration + channel))
        track[:, channel] += 0.08 * fire * (0.4 + 0.6 * np.sin(2 * np.pi * 7 * t / duration + channel) ** 2)
    for i in range(26):
        start = float(rng.uniform(0, duration))
        crackle = noise(float(rng.uniform(0.025, 0.09)), rng, decay=65.0) * float(rng.uniform(0.05, 0.14))
        add_periodic(track, start, crackle, float(rng.uniform(-0.9, 0.9)))
    for i, start in enumerate((2.2, 6.8, 11.7, 14.1)):
        bubble_t = np.arange(int(0.5 * SAMPLE_RATE)) / SAMPLE_RATE
        bubble = np.sin(2 * np.pi * (95 * bubble_t - 45 * bubble_t ** 2))
        bubble *= envelope(bubble_t, 0.5, 0.04, 0.25) * 0.09
        add_periodic(track, start, bubble, -0.4 + i * 0.25)
    return finish(track, 0.6)


def ambient_end():
    duration = 16.0
    count = int(duration * SAMPLE_RATE)
    rng = np.random.default_rng(SEED + 300)
    t = np.arange(count) / SAMPLE_RATE
    track = np.zeros((count, 2), dtype=np.float32)
    for channel in range(2):
        air = colored_noise(duration, rng, 100, 3200)
        high = colored_noise(duration, rng, 2200, 7500)
        track[:, channel] = 0.18 * air * (0.65 + 0.2 * np.sin(2 * np.pi * t / duration + channel))
        track[:, channel] += 0.035 * high * (0.4 + 0.6 * np.sin(2 * np.pi * 3 * t / duration + channel) ** 2)
    for i, note in enumerate((64, 71, 75, 78, 83)):
        add_periodic(track, i * duration / 5, tone(midi(note), 5.4, "glass", 0.022), -0.8 + i * 0.4)
    for i, start in enumerate((0.0, 5.3, 10.6)):
        pulse_t = np.arange(int(2.4 * SAMPLE_RATE)) / SAMPLE_RATE
        pulse = np.sin(2 * np.pi * (44 + i * 3) * pulse_t) * envelope(pulse_t, 2.4, 0.8, 1.1) * 0.06
        add_periodic(track, start, pulse, 0.0)
    return finish(track, 0.5)


def sfx_bank():
    rng = np.random.default_rng(SEED + 400)
    sounds = {}

    t = np.arange(int(0.28 * SAMPLE_RATE)) / SAMPLE_RATE
    whoosh = colored_noise(0.28, rng, 180, 4300) * np.sin(np.pi * t / 0.28) ** 2
    thump = np.sin(2 * np.pi * (105 * t - 90 * t * t)) * np.exp(-18 * t)
    sounds["sfx_attack_melee"] = 0.55 * whoosh + 0.3 * thump

    t = np.arange(int(0.2 * SAMPLE_RATE)) / SAMPLE_RATE
    sounds["sfx_attack_arrow"] = colored_noise(0.2, rng, 900, 7000) * np.sin(np.pi * t / 0.2) ** 2 * 0.7
    sounds["sfx_attack_arrow"] += np.sin(2 * np.pi * 680 * t) * np.exp(-28 * t) * 0.18

    t = np.arange(int(0.38 * SAMPLE_RATE)) / SAMPLE_RATE
    arcane = np.sin(2 * np.pi * (260 * t + 700 * t * t)) + 0.35 * np.sin(2 * np.pi * (520 * t + 1200 * t * t))
    sounds["sfx_attack_arcane"] = arcane * envelope(t, 0.38, 0.015, 0.16) * 0.42

    t = np.arange(int(0.72 * SAMPLE_RATE)) / SAMPLE_RATE
    ability = np.sin(2 * np.pi * (90 * t + 130 * t * t)) * np.exp(-3 * t)
    ability += 0.35 * np.sin(2 * np.pi * (360 * t + 480 * t * t))
    ability += 0.16 * colored_noise(0.72, rng, 300, 5200)
    sounds["sfx_ability"] = ability * envelope(t, 0.72, 0.02, 0.25) * 0.52

    t = np.arange(int(0.24 * SAMPLE_RATE)) / SAMPLE_RATE
    dodge = colored_noise(0.24, rng, 350, 6500) * np.sin(np.pi * t / 0.24) ** 2
    sounds["sfx_dodge"] = dodge * 0.62

    t = np.arange(int(0.2 * SAMPLE_RATE)) / SAMPLE_RATE
    impact = colored_noise(0.2, rng, 120, 5200) * np.exp(-25 * t)
    impact += 0.55 * np.sin(2 * np.pi * 82 * t) * np.exp(-22 * t)
    sounds["sfx_projectile_hit"] = impact * 0.65

    t = np.arange(int(0.65 * SAMPLE_RATE)) / SAMPLE_RATE
    death = np.sin(2 * np.pi * (145 * t - 80 * t * t)) + 0.35 * np.sin(2 * np.pi * (217 * t - 110 * t * t))
    death += 0.25 * colored_noise(0.65, rng, 70, 1200)
    sounds["sfx_enemy_death"] = death * envelope(t, 0.65, 0.008, 0.28) * np.exp(-2.8 * t) * 0.52

    def chime(notes, step, note_duration, amplitude=0.35):
        result = np.zeros(int((step * (len(notes) - 1) + note_duration) * SAMPLE_RATE), dtype=np.float32)
        for i, note in enumerate(notes):
            signal = tone(midi(note), note_duration, "bell", amplitude)
            start = int(i * step * SAMPLE_RATE)
            end = min(len(result), start + len(signal))
            result[start:end] += signal[:end - start]
        return result

    sounds["sfx_ui_confirm"] = chime((72, 79), 0.075, 0.18, 0.3)
    sounds["sfx_ui_pause"] = chime((67, 60), 0.09, 0.2, 0.3)
    sounds["sfx_ui_upgrade"] = chime((60, 64, 67, 72), 0.105, 0.38, 0.34)

    t = np.arange(int(1.15 * SAMPLE_RATE)) / SAMPLE_RATE
    rift = np.sin(2 * np.pi * (70 * t + 160 * t * t)) + 0.4 * np.sin(2 * np.pi * (140 * t + 350 * t * t))
    rift += 0.25 * colored_noise(1.15, rng, 150, 5000)
    sounds["sfx_rift_open"] = rift * envelope(t, 1.15, 0.08, 0.4) * 0.43

    sounds["sfx_victory"] = chime((60, 64, 67, 72, 76), 0.19, 0.72, 0.38)
    sounds["sfx_defeat"] = chime((60, 57, 53, 48), 0.22, 0.68, 0.36)
    return sounds


def main():
    OUTPUT.mkdir(parents=True, exist_ok=True)
    manifest = {
        "generator": "SourceAssets/Audio/generate_audio.py",
        "seed": SEED,
        "source": "Original procedural synthesis with numpy; no external samples or recordings.",
        "clips": [],
    }
    music = {
        "music_overworld": music_overworld,
        "music_nether": music_nether,
        "music_end": music_end,
        "ambient_overworld": ambient_overworld,
        "ambient_nether": ambient_nether,
        "ambient_end": ambient_end,
    }
    for name, factory in music.items():
        samples = factory()
        manifest["clips"].append(write_wav(name, samples))
        print(f"generated {name}.wav ({len(samples) / SAMPLE_RATE:.2f}s)")
    for name, samples in sfx_bank().items():
        fade = min(int(0.008 * SAMPLE_RATE), len(samples) // 4)
        if fade > 0:
            samples[:fade] *= np.linspace(0.0, 1.0, fade)
            samples[-fade:] *= np.linspace(1.0, 0.0, fade)
        peak = max(np.max(np.abs(samples)), 1e-9)
        samples = np.tanh(samples / peak * 1.15) * 0.82
        manifest["clips"].append(write_wav(name, samples))
        print(f"generated {name}.wav ({len(samples) / SAMPLE_RATE:.2f}s)")
    (OUTPUT / "audio_manifest.json").write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
    print(f"Wrote {len(manifest['clips'])} clips to {OUTPUT}")


if __name__ == "__main__":
    main()
