using UnityEngine;

namespace CubeRift
{
    /// <summary>
    /// Scene-local soundtrack, ambience and event-driven sound effects.
    /// Editor setup assigns the clips; runtime code does not load assets or allocate in Update.
    /// </summary>
    public sealed class DimensionAudioController : MonoBehaviour
    {
        private enum Dimension { Overworld, Nether, End }

        [Header("Music loops")]
        [SerializeField] private AudioClip overworldMusic;
        [SerializeField] private AudioClip netherMusic;
        [SerializeField] private AudioClip endMusic;

        [Header("Ambient loops")]
        [SerializeField] private AudioClip overworldAmbient;
        [SerializeField] private AudioClip netherAmbient;
        [SerializeField] private AudioClip endAmbient;

        [Header("Boss music")]
        [SerializeField] private AudioClip bossMusic;

        [Header("Combat SFX")]
        [SerializeField] private AudioClip meleeAttack;
        [SerializeField] private AudioClip arrowAttack;
        [SerializeField] private AudioClip arcaneAttack;
        [SerializeField] private AudioClip ability;
        [SerializeField] private AudioClip shieldCharge;
        [SerializeField] private AudioClip arrowRain;
        [SerializeField] private AudioClip riftChain;
        [SerializeField] private AudioClip dodge;
        [SerializeField] private AudioClip projectileImpact;
        [SerializeField] private AudioClip enemyDeath;

        [Header("Boss SFX")]
        [SerializeField] private AudioClip bossPhase;
        [SerializeField] private AudioClip bossSlam;
        [SerializeField] private AudioClip bossVolley;
        [SerializeField] private AudioClip bossDeath;

        [Header("UI and state SFX")]
        [SerializeField] private AudioClip uiConfirm;
        [SerializeField] private AudioClip uiPause;
        [SerializeField] private AudioClip uiUpgrade;
        [SerializeField] private AudioClip riftOpen;
        [SerializeField] private AudioClip victory;
        [SerializeField] private AudioClip defeat;

        [Header("Mix")]
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.42f;
        [SerializeField, Range(0f, 1f)] private float ambientVolume = 0.34f;
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.72f;
        [SerializeField, Range(0f, 1f)] private float uiVolume = 0.62f;
        [SerializeField, Min(0.05f)] private float crossfadeSeconds = 1.4f;
        [SerializeField, Min(0.05f)] private float pollInterval = 0.2f;

        private AudioSource[] musicSources;
        private AudioSource[] ambientSources;
        private Voices combatVoices;
        private Voices bossVoices;
        private Voices uiVoices;
        private float nextImpact, nextAccent;
        private AudioClip accent, gongImpact;
        private int accentCount;

        private static AudioClip BuildAccent()
        {
            const int rate = 24000;
            const int frames = rate * 14 / 100;
            var samples = new float[frames * 2];
            for (int i = 0; i < frames; ++i)
            {
                float t = (float)i / rate;
                float phase = 2f * Mathf.PI * t;
                float envelope = Mathf.Min(1f, t * 360f) * Mathf.Exp(-42f * t);
                float body = .41f * Mathf.Sin(phase * 880f) + .24f * Mathf.Sin(phase * 220f);
                samples[2*i] = envelope * (body + .14f * Mathf.Sin(phase * 1310f));
                samples[2*i+1] = envelope * (body + .14f * Mathf.Sin(phase * 1330f));
            }
            var clip = AudioClip.Create("Critical accent", frames, 2, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // A single metal impact, routed through the same mute, pan and effects
        // controls as the other combat cues. No audio source attached to the room.
        private void OnGong(Vector3 point)
        {
            if (userSfxVolume <= 0f) return;
            if (gongImpact == null)
            {
                const int rate = 24000;
                var data = new float[rate];
                for (int i = 0; i < data.Length; ++i)
                {
                    float t = (float)i / rate;
                    float a = t * Mathf.PI * 2f;
                    float decay = Mathf.Exp(-4.3f * t);
                    float body = .36f*Mathf.Sin(171f*a) + .25f*Mathf.Sin(175.5f*a);
                    float rim = .22f*Mathf.Sin(477f*a) + .15f*Mathf.Sin(802f*a) + .10f*Mathf.Sin(1341f*a);
                    data[i] = Mathf.Clamp01(Mathf.Min(450f*t,32f*(1f-t))) * decay * (body + decay*rim);
                }
                gongImpact = AudioClip.Create("Bronze strike", data.Length, 1, rate, false);
                gongImpact.SetData(data, 0);
            }
            PlayCombat(gongImpact, .73f, point: point);
        }

        private void OnHeroHit(Health target, float lost, float absorbed, bool critical, bool boss)
        {
            if ((!critical && !target.Finisher) || lost <= 0f || userSfxVolume <= 0f) return;
            if (Time.unscaledTime < nextAccent) return;
            nextAccent = Time.unscaledTime + .11f;
            PlayCombat(accent, .32f, point: target.transform.position);
            accentCount++;
        }
        private float nextDeath;
        private int mergedSounds;

        // A source plays one clip. Use an idle channel first, then replace the oldest.
        // Separate groups keep telegraphs and UI audible during simultaneous impacts.
        private sealed class Voices
        {
            private readonly AudioSource[] channels;
            private readonly float[] started;

            public Voices(DimensionAudioController owner, int count, int priority)
            {
                channels = new AudioSource[count];
                started = new float[count];
                for (int i = 0; i < count; ++i)
                {
                    channels[i] = owner.CreateSource(false);
                    channels[i].priority = priority;
                }
            }

            public void Play(AudioClip clip, float volume, float pan = 0f)
            {
                int slot = -1, oldest = 0, playing = 0;
                for (int i = 0; i < channels.Length; ++i)
                {
                    if (!channels[i].isPlaying)
                    {
                        if (slot < 0) slot = i;
                        continue;
                    }
                    ++playing;
                    if (started[i] < started[oldest]) oldest = i;
                }
                if (slot < 0) slot = oldest;
                var source = channels[slot];
                // Preserve the first impact, attenuate the tails piled on top of it.
                volume /= Mathf.Sqrt(1f + .62f * playing);
                started[slot] = Time.unscaledTime;
                source.Stop();
                source.panStereo = pan;
                source.clip = clip;
                source.volume = Mathf.Clamp01(volume);
                source.Play();
            }

            public void Stop()
            {
                foreach (var channel in channels) channel.Stop();
            }
        }
        private GameFlow flow;
        private Dimension currentDimension;
        private GameState lastState;
        private int activeMusic;
        private int activeAmbient;
        private float nextPollTime;
        private bool dimensionInitialized;
        private bool hasState;
        private int combatSfxCount;
        private int uiSfxCount;
        private BossBrain observedBoss;
        private bool bossMusicActive;
        private int bossSfxCount;
        private int secondarySfxCount;
        private float userMusicVolume = 0.42f;
        private float userSfxVolume = 0.72f;

        public void ApplySettings(GameSettingsSnapshot settings)
        {
            if (settings == null) return;
            userMusicVolume = Mathf.Clamp01(settings.MusicVolume);
            userSfxVolume = Mathf.Clamp01(settings.SfxVolume);
        }

        // Smooth gain curve leaves headroom for simultaneous transients. Both
        // controls remain independent and monotonic; saved slider values never change.
        private static float Gain(float knob) => knob / (1f + .5f * knob * knob);
        private float MusicGain => Gain(userMusicVolume);
        private float SfxGain => Gain(userSfxVolume);
        private float MixedAmbientVolume => ambientVolume * MusicGain / Mathf.Max(0.0001f, musicVolume);
        private float MixedUiVolume => uiVolume * SfxGain / Mathf.Max(0.0001f, sfxVolume);

        private AudioSource pulse;
        private AudioClip rhythm;
        private AudioClip syncedTrack;
        private int lastSample;
        private float tension;

        // A four-beat percussion stem at 120 BPM. Pitch follows the original score.
        private static AudioClip BuildRhythm()
        {
            const int rate = 22050;
            var samples = new float[rate * 2];
            var random = new System.Random(214);
            for (int step = 0; step < 8; step++)
            {
                bool bass = step == 0 || step == 4 || step == 7;
                float gain = step == 0 ? 1f : step == 4 ? .8f : step == 7 ? .38f : .26f;
                for (int i = 0; i < rate / 5; i++)
                {
                    float t = (float)i / rate;
                    float tone = bass
                        ? Mathf.Sin(2f * Mathf.PI * (54f*t + 1.65f*(1f-Mathf.Exp(-35f*t)))) * Mathf.Exp(-23f*t)
                        : ((float)random.NextDouble()*2f-1f) * Mathf.Exp(-96f*t);
                    samples[step * rate / 4 + i] = gain * tone * Mathf.Min(1f, t*500f) * Mathf.Clamp01((.2f-t)*100f);
                }
            }
            var clip = AudioClip.Create("Rift pulse", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void MixRhythm(float dt)
        {
            AudioSource score = musicSources[activeMusic];
            bool fighting = flow != null && flow.State == GameState.Playing && flow.EnemiesRemaining > 0;
            float target = 0f;
            if (fighting)
            {
                target = bossMusicActive && observedBoss != null
                    ? .4f + .3f * (observedBoss.Phase - 1)
                    : Mathf.Min(.52f, .12f * flow.EnemiesRemaining);
                if (flow.PlayerHealth.Current <= flow.PlayerHealth.Maximum * .3f)
                    target = Mathf.Min(1f, target + .18f);
            }
            tension = Mathf.MoveTowards(tension, target, dt * (target > tension ? .85f : 2f));
            if (score.clip == null || !score.isPlaying || tension <= 0f || userMusicVolume <= 0f)
            {
                pulse.volume = 0f;
                if (pulse.isPlaying) pulse.Stop();
                syncedTrack = null;
                return;
            }
            int sample = score.timeSamples;
            // Dimension WAV files have trimmed tails. Re-lock on each wrap.
            if (syncedTrack != score.clip || sample < lastSample || !pulse.isPlaying)
            {
                syncedTrack = score.clip;
                pulse.pitch = score.clip == bossMusic ? 1f : score.clip == endMusic ? .5f :
                    score.clip == netherMusic ? 80f/120f : 100f/120f;
                pulse.timeSamples = Mathf.RoundToInt((float)sample / score.clip.frequency *
                    rhythm.frequency * pulse.pitch) % rhythm.samples;
                if (!pulse.isPlaying) pulse.Play();
            }
            lastSample = sample;
            pulse.volume = Mathf.Min(score.volume, MusicGain) * .32f * tension;
        }

        private void OnDestroy()
        {
            if (rhythm != null) Destroy(rhythm);
            if (accent != null) Destroy(accent);
            if (gongImpact != null) Destroy(gongImpact);
        }

        private void Awake()
        {
            musicSources = new[] { CreateSource(true), CreateSource(true) };
            ambientSources = new[] { CreateSource(true), CreateSource(true) };
            pulse = CreateSource(true);
            rhythm = BuildRhythm();
            accent = BuildAccent();
            pulse.clip = rhythm;
            combatVoices = new Voices(this, 6, 128);
            bossVoices = new Voices(this, 2, 80);
            uiVoices = new Voices(this, 2, 96);
        }

        private void SyncSettings() => ApplySettings(GameSettings.Current);

        private void OnEnable()
        {
            GameSettings.Changed += SyncSettings;
            SyncSettings();
            WarriorController.AttackPerformed += OnAttack;
            WarriorController.AbilityPerformed += OnAbility;
            WarriorController.DodgePerformed += OnDodge;
            HeroSecondaryAbility.Performed += OnSecondaryAbility;
            CombatProjectile.ImpactOccurred += OnProjectileImpact;
            Health.HeroHit += OnHeroHit;
            OldGong.Struck += OnGong;
            nextPollTime = 0f;
            BindFlow();
            if (!dimensionInitialized) SetDimension(Dimension.Overworld);
            EnsureActiveLoopPlaying(musicSources[activeMusic]);
            EnsureActiveLoopPlaying(ambientSources[activeAmbient]);
        }

        private void OnDisable()
        {
            GameSettings.Changed -= SyncSettings;
            WarriorController.AttackPerformed -= OnAttack;
            WarriorController.AbilityPerformed -= OnAbility;
            WarriorController.DodgePerformed -= OnDodge;
            HeroSecondaryAbility.Performed -= OnSecondaryAbility;
            CombatProjectile.ImpactOccurred -= OnProjectileImpact;
            Health.HeroHit -= OnHeroHit;
            OldGong.Struck -= OnGong;
            UnbindFlow();
            UnbindBoss();
            StopSources();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float musicStep = dt * Mathf.Max(0.01f, musicVolume) / Mathf.Max(0.05f, crossfadeSeconds);
            float ambientStep = dt * Mathf.Max(0.01f, ambientVolume) / Mathf.Max(0.05f, crossfadeSeconds);
            FadePair(musicSources, activeMusic, MusicTargetVolume * .82f, musicStep);
            FadePair(ambientSources, activeAmbient, AmbientTargetVolume * .85f, ambientStep);

            MixRhythm(dt);
            if (Time.unscaledTime < nextPollTime) return;
            nextPollTime = Time.unscaledTime + Mathf.Max(0.05f, pollInterval);
            BindFlow();
            if (flow != null) SetDimension(ParseDimension(flow.DimensionName));
            UpdateBossPresence();
        }

        private AudioSource CreateSource(bool loop)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.volume = 0f;
            source.priority = loop ? 64 : 128;
            return source;
        }

        private static void EnsureActiveLoopPlaying(AudioSource source)
        {
            if (source.clip != null && !source.isPlaying) source.Play();
        }

        private void SetDimension(Dimension next)
        {
            if (dimensionInitialized && currentDimension == next) return;
            currentDimension = next;
            dimensionInitialized = true;
            BeginCrossfade(musicSources, ref activeMusic, bossMusicActive ? bossMusic : MusicClip(next));
            BeginCrossfade(ambientSources, ref activeAmbient, AmbientClip(next));
            Debug.Log($"AUDIO DIMENSION: {QaTel()}", this);
        }

        private static void BeginCrossfade(AudioSource[] sources, ref int activeIndex, AudioClip clip)
        {
            int nextIndex = 1 - activeIndex;
            AudioSource next = sources[nextIndex];
            next.Stop();
            next.clip = clip;
            next.volume = 0f;
            if (clip != null) next.Play();
            activeIndex = nextIndex;
        }

        private static void FadePair(AudioSource[] sources, int activeIndex, float targetVolume, float step)
        {
            AudioSource current = sources[activeIndex];
            AudioSource previous = sources[1 - activeIndex];
            current.volume = Mathf.MoveTowards(current.volume, targetVolume, step);
            previous.volume = Mathf.MoveTowards(previous.volume, 0f, step);
            if (previous.volume <= 0.0001f && previous.clip != null)
            {
                previous.Stop();
                previous.clip = null;
            }
        }

        private void BindFlow()
        {
            GameFlow next = GameFlow.Instance;
            if (flow == next) return;
            UnbindFlow();
            flow = next;
            if (flow == null) return;
            flow.StateChanged += OnStateChanged;
            flow.EnemyDied += OnEnemyDied;
            SetDimension(ParseDimension(flow.DimensionName));
            OnStateChanged(flow.State);
        }

        private void UnbindFlow()
        {
            if (flow == null) return;
            flow.StateChanged -= OnStateChanged;
            flow.EnemyDied -= OnEnemyDied;
            flow = null;
        }

        private void UpdateBossPresence()
        {
            BossBrain next = flow != null && flow.IsFinalRoom ? FindAnyObjectByType<BossBrain>() : null;
            if (observedBoss != next)
            {
                UnbindBoss();
                observedBoss = next;
                if (observedBoss != null)
                {
                    observedBoss.PhaseChanged += OnBossPhase;
                    observedBoss.AttackTelegraphed += OnBossAttack;
                }
            }

            Health health = observedBoss != null ? observedBoss.GetComponent<Health>() : null;
            bool shouldPlay = observedBoss != null && health != null && !health.IsDead &&
                flow != null && flow.State != GameState.Title;
            if (shouldPlay == bossMusicActive) return;
            bossMusicActive = shouldPlay;
            BeginCrossfade(musicSources, ref activeMusic, bossMusicActive ? bossMusic : MusicClip(currentDimension));
            Debug.Log($"AUDIO BOSS MUSIC: active={bossMusicActive} clip={ClipName(musicSources[activeMusic].clip)}", this);
        }

        private void UnbindBoss()
        {
            if (observedBoss == null) return;
            observedBoss.PhaseChanged -= OnBossPhase;
            observedBoss.AttackTelegraphed -= OnBossAttack;
            observedBoss = null;
        }

        private void OnBossPhase(int phase)
        {
            PlayCombat(bossPhase, .88f, true, observedBoss?.transform.position);
            bossSfxCount++;
            Debug.Log($"AUDIO BOSS PHASE: phase={phase}", this);
        }

        private void OnBossAttack(string attack)
        {
            string id = attack != null ? attack.ToLowerInvariant() : string.Empty;
            bool slam = id.Contains("slam") || id.Contains("melee") || id.Contains("smash") || id.Contains("eruption");
            PlayCombat(slam ? bossSlam : bossVolley, .9f, true, observedBoss?.transform.position);
            bossSfxCount++;
        }

        private void OnStateChanged(GameState next)
        {
            if (hasState && lastState == next) return;
            GameState previous = lastState;
            bool hadState = hasState;
            lastState = next;
            hasState = true;
            if (next == GameState.Playing) UpdateBossPresence();

            switch (next)
            {
                case GameState.Title:
                    if (hadState) PlayUi(uiConfirm, 0.65f);
                    break;
                case GameState.Playing:
                    if (previous == GameState.Title || previous == GameState.Paused) PlayUi(uiConfirm, 0.7f);
                    break;
                case GameState.Paused:
                    PlayUi(uiPause, 0.75f);
                    break;
                case GameState.Upgrade:
                case GameState.RelicDraft:
                case GameState.RouteChoice:
                    PlayUi(uiUpgrade, 0.8f);
                    break;
                case GameState.RiftOpen:
                    PlayUi(riftOpen, 0.85f);
                    break;
                case GameState.Transitioning:
                    PlayUi(riftOpen, 0.65f);
                    break;
                case GameState.Victory:
                    PlayUi(victory, 0.9f);
                    break;
                case GameState.Defeat:
                    PlayUi(defeat, 0.9f);
                    break;
            }
            Debug.Log($"AUDIO STATE: {next}; {QaTel()}", this);
        }

        private void OnAttack(HeroClass heroClass)
        {
            AudioClip clip = heroClass == HeroClass.Warrior ? meleeAttack :
                heroClass == HeroClass.Archer ? arrowAttack : arcaneAttack;
            PlayCombat(clip, 0.72f);
        }

        private void OnAbility(HeroClass heroClass) => PlayCombat(ability, 0.85f);

        private void OnSecondaryAbility(HeroClass heroClass, string abilityName)
        {
            AudioClip clip = heroClass == HeroClass.Warrior ? shieldCharge :
                heroClass == HeroClass.Archer ? arrowRain : riftChain;
            PlayCombat(clip, .69f);
            secondarySfxCount++;
            if (RunSaveSystem.IsQaIsolated) Debug.Log($"AUDIO SECONDARY: class={heroClass} name={abilityName} clip={ClipName(clip)}", this);
        }

        private void OnDodge() => PlayCombat(dodge, 0.62f);

        private void OnProjectileImpact(Vector3 point, bool hitTarget)
        {
            if (Time.unscaledTime < nextImpact) { mergedSounds++; return; }
            nextImpact = Time.unscaledTime + 0.045f;
            float distanceScale = 1f;
            Camera mainCamera = Camera.main;
            if (mainCamera != null)
            {
                float distance = Vector3.Distance(point, mainCamera.transform.position);
                distanceScale = Mathf.Lerp(1f, 0.25f, Mathf.Clamp01(distance / 45f));
            }
            PlayCombat(projectileImpact, (hitTarget ? 0.72f : 0.38f) * distanceScale, point: point);
        }

        private void OnEnemyDied(Health enemy)
        {
            if (enemy.GetComponent<BossBrain>() != null)
            {
                PlayCombat(bossDeath, .88f, true, enemy.transform.position);
                bossSfxCount++;
                UpdateBossPresence();
            }
            else
            {
                if (Time.unscaledTime < nextDeath) { mergedSounds++; return; }
                nextDeath = Time.unscaledTime + 0.075f;
                PlayCombat(enemyDeath, .66f, point: enemy.transform.position);
            }
        }

        private void PlayCombat(AudioClip clip, float scale, bool boss = false, Vector3? point = null)
        {
            if (clip == null || userSfxVolume <= 0f) return;
            float pan = 0f;
            if (point.HasValue)
            {
                Camera view = Camera.main;
                if (view != null)
                {
                    Vector3 local = view.transform.InverseTransformPoint(point.Value);
                    // Screen-relative direction with a soft centre and no hard ear isolation.
                    pan = Mathf.Clamp(local.x / Mathf.Max(4f, Mathf.Abs(local.z) * .75f), -.62f, .62f);
                }
            }
            (boss ? bossVoices : combatVoices).Play(clip, SfxGain * scale, pan);
            combatSfxCount++;
        }

        private void PlayUi(AudioClip clip, float scale)
        {
            if (clip == null || MixedUiVolume <= 0f) return;
            uiVoices.Play(clip, MixedUiVolume * scale);
            uiSfxCount++;
        }

        private float MusicTargetVolume
        {
            get
            {
                if (!hasState) return MusicGain;
                if (lastState == GameState.Paused) return MusicGain * 0.3f;
                if (lastState == GameState.Upgrade || lastState == GameState.RelicDraft || lastState == GameState.RouteChoice || lastState == GameState.Title) return MusicGain * 0.6f;
                if (lastState == GameState.Defeat) return MusicGain * 0.45f;
                return MusicGain;
            }
        }

        private float AmbientTargetVolume
        {
            get
            {
                if (!hasState) return MixedAmbientVolume;
                if (lastState == GameState.Paused) return MixedAmbientVolume * 0.25f;
                if (lastState == GameState.Title || lastState == GameState.Upgrade || lastState == GameState.RelicDraft || lastState == GameState.RouteChoice) return MixedAmbientVolume * 0.55f;
                return MixedAmbientVolume;
            }
        }

        private AudioClip MusicClip(Dimension dimension)
        {
            if (dimension == Dimension.Nether) return netherMusic;
            if (dimension == Dimension.End) return endMusic;
            return overworldMusic;
        }

        private AudioClip AmbientClip(Dimension dimension)
        {
            if (dimension == Dimension.Nether) return netherAmbient;
            if (dimension == Dimension.End) return endAmbient;
            return overworldAmbient;
        }

        private static Dimension ParseDimension(string dimensionName)
        {
            if (dimensionName == "NETHER") return Dimension.Nether;
            if (dimensionName == "END" || dimensionName == "THE_END") return Dimension.End;
            return Dimension.Overworld;
        }

        private static string DimensionLabel(Dimension dimension)
        {
            if (dimension == Dimension.Nether) return "NETHER";
            if (dimension == Dimension.End) return "END";
            return "OVERWORLD";
        }

        private static string ClipName(AudioClip clip) => clip != null ? clip.name : "None";

        public string QaTel()
        {
            AudioSource music = musicSources[activeMusic];
            AudioSource previousMusic = musicSources[1 - activeMusic];
            AudioSource ambient = ambientSources[activeAmbient];
            AudioSource previousAmbient = ambientSources[1 - activeAmbient];
            return $"dimension={DimensionLabel(currentDimension)} state={(hasState ? lastState.ToString() : "Unknown")} " +
                   $"music={ClipName(music.clip)} music_playing={music.isPlaying} music_volume={music.volume:0.00} " +
                   $"music_fade_from={ClipName(previousMusic.clip)} ambient={ClipName(ambient.clip)} " +
                   $"ambient_playing={ambient.isPlaying} ambient_volume={ambient.volume:0.00} " +
                   $"ambient_fade_from={ClipName(previousAmbient.clip)} combat_sfx={combatSfxCount} accents={accentCount} ui_sfx={uiSfxCount} merged_sfx={mergedSounds} " +
                   $"boss_music={bossMusicActive} boss_sfx={bossSfxCount} secondary_sfx={secondarySfxCount} " +
                   $"pulse={pulse.volume:0.000} tension={tension:0.00} tempo={pulse.pitch*120f:0} settings_music={userMusicVolume:0.00} settings_sfx={userSfxVolume:0.00} mixed_ui={MixedUiVolume:0.00}";
        }

        private void StopSources()
        {
            if (musicSources != null)
                for (int i = 0; i < musicSources.Length; i++) musicSources[i].Stop();
            if (ambientSources != null)
                for (int i = 0; i < ambientSources.Length; i++) ambientSources[i].Stop();
            pulse?.Stop();
            combatVoices?.Stop();
            bossVoices?.Stop();
            uiVoices?.Stop();
            nextImpact = nextAccent = nextDeath = 0f;
        }
    }
}
