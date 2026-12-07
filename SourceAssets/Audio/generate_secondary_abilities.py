#!/usr/bin/env python3
"""Generate three original secondary-ability sound effects for CubeRift.

Only Python and NumPy are required. All audio is synthesized from oscillators,
integrated pitch sweeps and seeded FFT-shaped noise; no recordings or external
samples are used. Running this file also validates the WAV data read back from
disk and prints duration, sample peak and RMS for every clip.

Run from any directory:
    python SourceAssets/Audio/generate_secondary_abilities.py
"""

from pathlib import Path
import math
import wave

import numpy as np

SAMPLE_RATE = 44100
ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / "Assets" / "Audio" / "Abilities"
SEED = 6120626

EXPECTED = {
    "shield_charge.wav": {"duration": 1.02, "channels": 2},
    "arrow_rain.wav": {"duration": 1.30, "channels": 2},
    "rift_chain.wav": {"duration": 1.16, "channels": 2},
}


def timebase(duration):
    count = int(round(duration * SAMPLE_RATE))
    return np.arange(count, dtype=np.float64) / SAMPLE_RATE


def envelope(t, duration, attack=0.005, release=0.08):
    """Click-free raised-sine attack and release."""
    env = np.ones_like(t)
    if attack > 0.0:
        env *= np.sin(np.clip(t / attack, 0.0, 1.0) * np.pi / 2.0) ** 2
    if release > 0.0:
        env *= np.sin(np.clip((duration - t) / release, 0.0, 1.0) * np.pi / 2.0) ** 2
    return env


def equal_power_pan(pan):
    angle = (np.clip(pan, -1.0, 1.0) + 1.0) * np.pi / 4.0
    return math.cos(angle), math.sin(angle)


def add(track, start_seconds, signal, pan=0.0):
    """Mix a mono event into a stereo track without wrapping its tail."""
    start = int(round(start_seconds * SAMPLE_RATE))
    if start >= len(track) or start < 0:
        return
    end = min(len(track), start + len(signal))
    left, right = equal_power_pan(pan)
    track[start:end, 0] += signal[:end - start] * left
    track[start:end, 1] += signal[:end - start] * right


def colored_noise(duration, rng, low_hz, high_hz):
    """Unit-RMS band-shaped noise with zero DC and a zero Nyquist bin."""
    count = int(round(duration * SAMPLE_RATE))
    frequencies = np.fft.rfftfreq(count, 1.0 / SAMPLE_RATE)
    spectrum = rng.standard_normal(len(frequencies)) + 1j * rng.standard_normal(len(frequencies))
    low = np.clip((frequencies - low_hz) / max(low_hz * 0.40, 1.0), 0.0, 1.0)
    high = np.clip((high_hz - frequencies) / max(high_hz * 0.30, 1.0), 0.0, 1.0)
    spectrum *= low * high
    spectrum[0] = 0.0
    spectrum[-1] = 0.0
    signal = np.fft.irfft(spectrum, n=count)
    signal /= max(float(np.sqrt(np.mean(signal ** 2))), 1e-12)
    return signal


def sweep(start_hz, end_hz, duration, decay=0.0, amplitude=1.0):
    """Exponential pitch sweep using a continuous integrated phase."""
    t = timebase(duration)
    ratio = max(end_hz / start_hz, 1e-9)
    if abs(math.log(ratio)) < 1e-9:
        cycles = start_hz * t
    else:
        rate = math.log(ratio) / duration
        cycles = start_hz * np.expm1(rate * t) / rate
    signal = np.sin(2.0 * np.pi * cycles)
    if decay > 0.0:
        signal *= np.exp(-decay * t)
    return signal * amplitude


def metal(freq, duration, amplitude=1.0):
    """Inharmonic, quickly decaying partials shared by the combat sound set."""
    t = timebase(duration)
    phase = 2.0 * np.pi * freq * t
    signal = np.sin(phase) * np.exp(-3.8 * t / duration)
    signal += 0.48 * np.sin(1.413 * phase + 0.2) * np.exp(-5.4 * t / duration)
    signal += 0.27 * np.sin(2.173 * phase + 0.7) * np.exp(-7.0 * t / duration)
    signal += 0.13 * np.sin(3.917 * phase + 1.1) * np.exp(-9.0 * t / duration)
    return signal * envelope(t, duration, 0.002, min(0.16, duration * 0.35)) * amplitude


def new_track(duration):
    return np.zeros((int(round(duration * SAMPLE_RATE)), 2), dtype=np.float64)


def shield_charge(rng):
    """Warrior: a compact shield impact followed by a dense metallic rush."""
    duration = 1.02
    track = new_track(duration)

    # Weight stays below the bright metal so the ability reads through music.
    drive = sweep(74.0, 142.0, 0.76, decay=2.0, amplitude=0.34)
    drive += 0.13 * np.sin(2.0 * np.pi * 55.0 * timebase(0.76)) * np.exp(-4.0 * timebase(0.76))
    drive *= envelope(timebase(0.76), 0.76, 0.003, 0.23)
    add(track, 0.0, drive, 0.0)

    impact = colored_noise(0.25, rng, 70.0, 4300.0)
    impact *= np.exp(-19.0 * timebase(0.25)) * 0.24
    impact *= envelope(timebase(0.25), 0.25, 0.001, 0.07)
    add(track, 0.0, impact, 0.0)

    # E/B-centred resonances connect the effect to the established boss palette.
    add(track, 0.0, metal(164.81, 0.88, 0.26), -0.08)
    add(track, 0.055, metal(246.94, 0.72, 0.18), 0.20)
    add(track, 0.16, metal(329.63, 0.54, 0.10), -0.30)

    rush = sweep(245.0, 1580.0, 0.63, decay=1.8, amplitude=0.12)
    rush += 0.045 * sweep(367.5, 2370.0, 0.63, decay=2.4)
    rush *= envelope(timebase(0.63), 0.63, 0.012, 0.20)
    add(track, 0.055, rush, 0.12)

    # Independent bands create width without delaying the initial transient.
    air_left = colored_noise(0.84, rng, 130.0, 6500.0)
    air_right = colored_noise(0.84, rng, 130.0, 6500.0)
    t = timebase(0.84)
    air_env = envelope(t, 0.84, 0.012, 0.27)
    air_env *= 0.10 + 0.13 * np.sin(np.pi * t / 0.84) ** 2
    add(track, 0.035, air_left * air_env, -0.42)
    add(track, 0.035, air_right * air_env, 0.42)

    for start, freq, pan in ((0.24, 740.0, -0.52), (0.34, 932.0, 0.48), (0.45, 622.0, -0.16)):
        scrape = metal(freq, 0.31, 0.042)
        add(track, start, scrape, pan)
    return track


def arrow_shot(rng, variant):
    """One bow release plus a short, airy descending flight tone."""
    duration = 0.35 + 0.012 * (variant % 3)
    t = timebase(duration)
    air = colored_noise(duration, rng, 850.0, 11800.0)
    air *= envelope(t, duration, 0.003, 0.14) * np.exp(-2.8 * t) * 0.14
    flight = sweep(2450.0 + 95.0 * variant, 690.0 + 24.0 * variant,
                   duration, decay=4.1, amplitude=0.045)
    flight *= envelope(t, duration, 0.004, 0.10)
    string_t = timebase(0.105)
    string = np.sin(2.0 * np.pi * (720.0 + 43.0 * variant) * string_t)
    string += 0.32 * np.sin(2.0 * np.pi * (1447.0 + 71.0 * variant) * string_t + 0.3)
    string *= np.exp(-43.0 * string_t) * envelope(string_t, 0.105, 0.001, 0.032) * 0.052
    shot = air + flight
    shot[:len(string)] += string
    return shot


def arrow_rain(rng):
    """Archer: eight staggered releases and a wide, light rain of landings."""
    duration = 1.30
    track = new_track(duration)

    starts = (0.00, 0.072, 0.151, 0.235, 0.318, 0.405, 0.495, 0.585)
    pans = (-0.68, 0.42, -0.24, 0.76, -0.82, 0.18, 0.60, -0.46)
    for i, (start, pan) in enumerate(zip(starts, pans)):
        add(track, start, arrow_shot(rng, i), pan)

    # A soft continuous air band binds separate arrows into one ability.
    t = timebase(1.08)
    air_env = envelope(t, 1.08, 0.025, 0.34) * 0.034
    add(track, 0.08, colored_noise(1.08, rng, 1200.0, 13000.0) * air_env, -0.25)
    add(track, 0.08, colored_noise(1.08, rng, 1200.0, 13000.0) * air_env, 0.25)

    landings = ((0.64, -0.72), (0.72, 0.30), (0.81, 0.78), (0.90, -0.20),
                (0.985, 0.55), (1.07, -0.52))
    for i, (start, pan) in enumerate(landings):
        t = timebase(0.205)
        whistle = sweep(3550.0 + i * 115.0, 920.0 + i * 31.0,
                        0.205, decay=8.0, amplitude=0.034)
        whistle *= envelope(t, 0.205, 0.002, 0.055)
        patter = colored_noise(0.12, rng, 1700.0, 12600.0)
        patter *= np.exp(-34.0 * timebase(0.12)) * 0.065
        patter *= envelope(timebase(0.12), 0.12, 0.001, 0.035)
        add(track, start, whistle, pan)
        add(track, start + 0.135, patter, pan)
    return track


def crackle(duration, rng, count=11):
    """Seeded micro-discharges; differentiated noise removes the low edge."""
    result = np.zeros(int(round(duration * SAMPLE_RATE)), dtype=np.float64)
    for _ in range(count):
        start = int(rng.integers(0, max(1, len(result) - 100)))
        length = int(min(rng.integers(int(0.002 * SAMPLE_RATE), int(0.011 * SAMPLE_RATE)),
                         len(result) - start))
        if length < 3:
            continue
        burst = rng.standard_normal(length)
        burst = np.concatenate(([0.0], np.diff(burst)))
        burst *= np.exp(-np.linspace(0.0, 7.0, length))
        burst *= np.sin(np.linspace(0.0, np.pi, length)) ** 2
        result[start:start + length] += burst * rng.uniform(0.035, 0.085)
    return result


def electric_arc(rng, variant):
    """A falling carrier, ring-modulated edge and asymmetric crackle bursts."""
    duration = 0.255
    t = timebase(duration)
    carrier = sweep(2100.0 + 170.0 * variant, 260.0 + 24.0 * variant,
                    duration, decay=6.8, amplitude=0.17)
    carrier *= 0.72 + 0.28 * np.sin(2.0 * np.pi * (71.0 + variant * 4.0) * t + 0.4)
    carrier = np.tanh(carrier * 2.2)
    noise = colored_noise(duration, rng, 1350.0, 15600.0)
    noise *= np.exp(-17.0 * t) * 0.15
    arc = carrier + noise + crackle(duration, rng, count=13)
    arc *= envelope(t, duration, 0.001, 0.065)
    return arc


def rift_chain(rng):
    """Mage: five crunchy arcs jump across the field over an arcane tail."""
    duration = 1.16
    track = new_track(duration)

    hum_t = timebase(0.88)
    hum = sweep(92.0, 214.0, 0.88, decay=2.0, amplitude=0.12)
    hum += 0.042 * np.sin(2.0 * np.pi * 311.0 * hum_t + 0.35 * np.sin(2.0 * np.pi * 27.0 * hum_t))
    hum *= np.exp(-2.4 * hum_t) * envelope(hum_t, 0.88, 0.004, 0.29)
    add(track, 0.0, hum, 0.0)

    starts = (0.00, 0.145, 0.295, 0.445, 0.605)
    pans = (-0.72, 0.52, -0.30, 0.78, -0.08)
    for i, (start, pan) in enumerate(zip(starts, pans)):
        add(track, start, electric_arc(rng, i), pan)
        # A quieter answering arc gives each chain jump an electrical snap-back.
        answer = sweep(420.0 + i * 35.0, 2650.0 + i * 130.0,
                       0.14, decay=12.0, amplitude=0.052)
        answer *= envelope(timebase(0.14), 0.14, 0.001, 0.045)
        add(track, start + 0.035, answer, -pan * 0.65)

    t = timebase(0.48)
    tail = colored_noise(0.48, rng, 1700.0, 14500.0)
    tail *= np.exp(-7.5 * t) * envelope(t, 0.48, 0.003, 0.19) * 0.060
    add(track, 0.64, tail, 0.18)
    add(track, 0.70, crackle(0.38, rng, count=15), -0.20)
    add(track, 0.69, metal(1318.51, 0.39, 0.033), 0.32)
    return track


def finish(track, target_peak):
    """Remove DC, protect endpoints, soft-saturate and retain headroom."""
    track = np.asarray(track, dtype=np.float64)
    assert track.ndim == 2 and track.shape[1] == 2
    assert np.all(np.isfinite(track)), "non-finite synthesis output"
    track -= np.mean(track, axis=0, keepdims=True)
    fade_in = min(int(0.006 * SAMPLE_RATE), len(track) // 4)
    fade_out = min(int(0.040 * SAMPLE_RATE), len(track) // 4)
    track[:fade_in] *= np.sin(np.linspace(0.0, np.pi / 2.0, fade_in))[:, None] ** 2
    track[-fade_out:] *= np.sin(np.linspace(np.pi / 2.0, 0.0, fade_out))[:, None] ** 2
    track = np.tanh(track * 1.16)
    track -= np.mean(track, axis=0, keepdims=True)
    track[:32] *= np.linspace(0.0, 1.0, 32)[:, None]
    track[-64:] *= np.linspace(1.0, 0.0, 64)[:, None]
    track *= target_peak / max(float(np.max(np.abs(track))), 1e-12)
    track[0] = 0.0
    track[-1] = 0.0
    return track.astype(np.float32)


def write_wav(name, samples):
    path = OUTPUT / name
    pcm = np.rint(np.clip(samples, -1.0, 1.0) * 32767.0).astype("<i2")
    with wave.open(str(path), "wb") as wav:
        wav.setnchannels(samples.shape[1])
        wav.setsampwidth(2)
        wav.setframerate(SAMPLE_RATE)
        wav.writeframes(pcm.tobytes())
    return path


def validate_wav(path, rules):
    """Validate the actual PCM payload after writing, not the float source."""
    with wave.open(str(path), "rb") as wav:
        channels = wav.getnchannels()
        rate = wav.getframerate()
        width = wav.getsampwidth()
        frames = wav.getnframes()
        compression = wav.getcomptype()
        raw = wav.readframes(frames)

    assert compression == "NONE", f"{path.name}: compressed WAV is not PCM"
    assert rate == SAMPLE_RATE, f"{path.name}: expected {SAMPLE_RATE} Hz, got {rate}"
    assert width == 2, f"{path.name}: expected 16-bit PCM, got {width * 8}-bit"
    assert channels == rules["channels"], f"{path.name}: unexpected channel count {channels}"
    assert frames > 0 and len(raw) == frames * channels * width, f"{path.name}: empty/truncated payload"

    codes = np.frombuffer(raw, dtype="<i2").reshape(-1, channels)
    samples = codes.astype(np.float64) / 32768.0
    assert np.all(np.isfinite(samples)), f"{path.name}: NaN or infinite samples"
    duration = frames / rate
    assert 0.5 <= duration <= 1.4, f"{path.name}: duration {duration:.3f}s is out of range"
    assert abs(duration - rules["duration"]) <= 1.0 / rate, f"{path.name}: unexpected duration"

    peak = float(np.max(np.abs(samples)))
    rms = float(np.sqrt(np.mean(samples ** 2)))
    dc = float(np.max(np.abs(np.mean(samples, axis=0))))
    max_code = int(np.max(np.abs(codes.astype(np.int32))))
    clipped = int(np.count_nonzero(np.abs(codes.astype(np.int32)) >= 32767))
    active_fraction = float(np.mean(np.max(np.abs(samples), axis=1) > 0.01))
    endpoints = float(np.max(np.abs(samples[[0, -1]])))

    assert 0.05 < peak <= 0.90, f"{path.name}: unsafe or near-silent peak {peak:.6f}"
    assert max_code < 32767 and clipped == 0, f"{path.name}: full-scale/clipped PCM samples"
    assert 0.025 <= rms <= 0.40, f"{path.name}: RMS {rms:.6f} indicates silence or excessive loudness"
    assert active_fraction >= 0.05, f"{path.name}: too little non-silent audio"
    assert dc <= 0.002, f"{path.name}: DC offset {dc:.6f}"
    assert endpoints == 0.0, f"{path.name}: non-zero one-shot endpoint"

    return {
        "duration": duration,
        "peak": peak,
        "peak_dbfs": 20.0 * math.log10(max(peak, 1e-12)),
        "rms": rms,
        "dc": dc,
        "channels": channels,
        "rate": rate,
        "frames": frames,
        "active_fraction": active_fraction,
        "bytes": path.stat().st_size,
    }


def main():
    OUTPUT.mkdir(parents=True, exist_ok=True)
    sounds = {
        "shield_charge.wav": finish(shield_charge(np.random.default_rng(SEED + 10)), 0.80),
        "arrow_rain.wav": finish(arrow_rain(np.random.default_rng(SEED + 20)), 0.78),
        "rift_chain.wav": finish(rift_chain(np.random.default_rng(SEED + 30)), 0.82),
    }
    total_bytes = 0
    for name, samples in sounds.items():
        path = write_wav(name, samples)
        stats = validate_wav(path, EXPECTED[name])
        total_bytes += stats["bytes"]
        print(f"{name}: duration={stats['duration']:.3f}s, peak={stats['peak']:.6f} "
              f"({stats['peak_dbfs']:.2f} dBFS), RMS={stats['rms']:.6f}; "
              f"{stats['rate']} Hz, 16-bit PCM, {stats['channels']}ch, "
              f"DC={stats['dc']:.7f}, active={stats['active_fraction']:.1%} — OK")
    print(f"Generated and validated {len(sounds)} original clips, {total_bytes} bytes total: {OUTPUT}")


if __name__ == "__main__":
    main()
