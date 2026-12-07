# CubeRift audio source

All WAV files in `Assets/Audio` are original procedural audio generated for CubeRift.
No external recordings, samples, music, or sound libraries are used.

- Generator: `SourceAssets/Audio/generate_audio.py`
- Dependencies: Python and numpy only
- Deterministic seed: `6042026`
- Output format: 16-bit PCM WAV, 22050 Hz; stereo music/ambience, mono SFX
- Rebuild: `python SourceAssets/Audio/generate_audio.py` from the project root

The three musical loops use separate harmony, tempo, orchestration, and synthesis:
warm plucked/strings-and-flute OVERWORLD, dark pulsing NETHER, and sparse glass-like END.
Ambient loops are synthesized from filtered noise and periodic tonal events. Notes that
cross a loop boundary wrap into its beginning to preserve continuous playback.

`Assets/Audio/audio_manifest.json` records clip durations and channel formats.

## Boss audio package

The five WAV files in `Assets/Audio/Boss` are also original procedural synthesis created
specifically for CubeRift. They use no external recordings, samples, music, or sound libraries.

- Generator: `SourceAssets/Audio/generate_boss_audio.py`
- Validator: `SourceAssets/Audio/validate_boss_audio.py`
- Dependencies: Python and numpy only
- Deterministic seed: `6122026`
- Output format: 16-bit PCM WAV, 22050 Hz; stereo `music_boss`, mono boss SFX
- Rebuild: `python SourceAssets/Audio/generate_boss_audio.py` from the project root
- Validate: `python SourceAssets/Audio/validate_boss_audio.py` from the project root

`music_boss.wav` is a 40-second, 120 BPM loop with a 3+3+2 syncopated bass rhythm,
E-Phrygian harmony, metallic accents, and a dominant final bar that resolves across the
loop boundary. Wrapped note tails and periodic FFT noise keep the join continuous.
`boss_phase.wav`, `boss_slam.wav`, `boss_volley.wav`, and `boss_death.wav` are separate
one-shot signals for phase changes, heavy impacts, magical projectiles, and the final
collapse with a restrained victory resolution. SFX endpoints are faded to digital zero.
