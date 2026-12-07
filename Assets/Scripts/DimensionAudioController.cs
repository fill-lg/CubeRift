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
        private AudioSource sfxSource;
        private AudioSource uiSource;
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

        private float MixedAmbientVolume => ambientVolume * userMusicVolume / Mathf.Max(0.0001f, musicVolume);
        private float MixedUiVolume => uiVolume * userSfxVolume / Mathf.Max(0.0001f, sfxVolume);

        private void Awake()
        {
            musicSources = new[] { CreateSource("Music", true), CreateSource("Music", true) };
            ambientSources = new[] { CreateSource("Ambient", true), CreateSource("Ambient", true) };
            sfxSource = CreateSource("Combat SFX", false);
            uiSource = CreateSource("UI SFX", false);
            sfxSource.volume = 1f;
            uiSource.volume = 1f;
        }

        private void OnEnable()
        {
            WarriorController.AttackPerformed += OnAttack;
            WarriorController.AbilityPerformed += OnAbility;
            WarriorController.DodgePerformed += OnDodge;
            HeroSecondaryAbility.Performed += OnSecondaryAbility;
            CombatProjectile.ImpactOccurred += OnProjectileImpact;
            nextPollTime = 0f;
            BindFlow();
            if (!dimensionInitialized) SetDimension(Dimension.Overworld);
            EnsureActiveLoopPlaying(musicSources[activeMusic]);
            EnsureActiveLoopPlaying(ambientSources[activeAmbient]);
        }

        private void OnDisable()
        {
            WarriorController.AttackPerformed -= OnAttack;
            WarriorController.AbilityPerformed -= OnAbility;
            WarriorController.DodgePerformed -= OnDodge;
            HeroSecondaryAbility.Performed -= OnSecondaryAbility;
            CombatProjectile.ImpactOccurred -= OnProjectileImpact;
            UnbindFlow();
            UnbindBoss();
            StopSources();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float musicStep = dt * Mathf.Max(0.01f, musicVolume) / Mathf.Max(0.05f, crossfadeSeconds);
            float ambientStep = dt * Mathf.Max(0.01f, ambientVolume) / Mathf.Max(0.05f, crossfadeSeconds);
            FadePair(musicSources, activeMusic, MusicTargetVolume, musicStep);
            FadePair(ambientSources, activeAmbient, AmbientTargetVolume, ambientStep);

            if (Time.unscaledTime < nextPollTime) return;
            nextPollTime = Time.unscaledTime + Mathf.Max(0.05f, pollInterval);
            BindFlow();
            if (flow != null) SetDimension(ParseDimension(flow.DimensionName));
            UpdateBossPresence();
        }

        private AudioSource CreateSource(string role, bool loop)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.name = role;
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
            PlayCombat(bossPhase, 0.95f);
            bossSfxCount++;
            Debug.Log($"AUDIO BOSS PHASE: phase={phase}", this);
        }

        private void OnBossAttack(string attack)
        {
            string id = attack != null ? attack.ToLowerInvariant() : string.Empty;
            bool slam = id.Contains("slam") || id.Contains("melee") || id.Contains("smash");
            PlayCombat(slam ? bossSlam : bossVolley, 0.9f);
            bossSfxCount++;
        }

        private void OnStateChanged(GameState next)
        {
            if (hasState && lastState == next) return;
            GameState previous = lastState;
            bool hadState = hasState;
            lastState = next;
            hasState = true;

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
            PlayCombat(clip, 0.9f);
            secondarySfxCount++;
            Debug.Log($"AUDIO SECONDARY: class={heroClass} name={abilityName} clip={ClipName(clip)}", this);
        }

        private void OnDodge() => PlayCombat(dodge, 0.62f);

        private void OnProjectileImpact(Vector3 point, bool hitTarget)
        {
            float distanceScale = 1f;
            Camera mainCamera = Camera.main;
            if (mainCamera != null)
            {
                float distance = Vector3.Distance(point, mainCamera.transform.position);
                distanceScale = Mathf.Lerp(1f, 0.25f, Mathf.Clamp01(distance / 45f));
            }
            PlayCombat(projectileImpact, (hitTarget ? 0.72f : 0.38f) * distanceScale);
        }

        private void OnEnemyDied(Health enemy)
        {
            if (enemy.GetComponent<BossBrain>() != null)
            {
                PlayCombat(bossDeath, 0.95f);
                bossSfxCount++;
                UpdateBossPresence();
            }
            else PlayCombat(enemyDeath, 0.72f);
        }

        private void PlayCombat(AudioClip clip, float scale)
        {
            if (clip == null || sfxSource == null) return;
            sfxSource.PlayOneShot(clip, Mathf.Clamp01(userSfxVolume * scale));
            combatSfxCount++;
        }

        private void PlayUi(AudioClip clip, float scale)
        {
            if (clip == null || uiSource == null) return;
            uiSource.PlayOneShot(clip, Mathf.Clamp01(MixedUiVolume * scale));
            uiSfxCount++;
        }

        private float MusicTargetVolume
        {
            get
            {
                if (!hasState) return userMusicVolume;
                if (lastState == GameState.Paused) return userMusicVolume * 0.3f;
                if (lastState == GameState.Upgrade || lastState == GameState.RelicDraft || lastState == GameState.RouteChoice || lastState == GameState.Title) return userMusicVolume * 0.6f;
                if (lastState == GameState.Defeat) return userMusicVolume * 0.45f;
                return userMusicVolume;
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
                   $"ambient_fade_from={ClipName(previousAmbient.clip)} combat_sfx={combatSfxCount} ui_sfx={uiSfxCount} " +
                   $"boss_music={bossMusicActive} boss_sfx={bossSfxCount} secondary_sfx={secondarySfxCount} " +
                   $"settings_music={userMusicVolume:0.00} settings_sfx={userSfxVolume:0.00} mixed_ui={MixedUiVolume:0.00}";
        }

        private void StopSources()
        {
            if (musicSources != null)
                for (int i = 0; i < musicSources.Length; i++) musicSources[i].Stop();
            if (ambientSources != null)
                for (int i = 0; i < ambientSources.Length; i++) ambientSources[i].Stop();
            if (sfxSource != null) sfxSource.Stop();
            if (uiSource != null) uiSource.Stop();
        }
    }
}
