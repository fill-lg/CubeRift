# Progress

## Done

- Unity `6000.6.12f1`, active Personal licence, URP, Input System, Cinemachine, AI Navigation, uGUI/TextMeshPro.
- Three selectable heroes with persistent selection across in-app scene restarts: Warrior, Archer and Mage. Title buttons and keys 1/2/3 configure health, movement, attacks, model and animation.
- Warrior: 120 HP, 5.5 m/s, 25 melee damage. Archer: 90 HP, 5.9 m/s, 18 projectile damage and 22 m range. Mage: 85 HP, 5.2 m/s, 34 projectile damage, 18 m range and 2.15 m splash radius.
- Warrior RMB `Whirlwind`: 6 s cooldown, 1.6× attack damage to all enemies in a 3.4 m base radius. Wide Arc expands this radius. `Cyclone Mastery` adds 0.35 m radius and removes 0.5 s cooldown.
- Archer RMB `Fan Volley`: 5 s cooldown, five real arrows in a 28-degree spread at 0.8× attack damage each and 1.1× projectile speed. Progression modifies arrow speed, range and damage. `Volley Mastery` adds two arrows and removes 0.4 s cooldown; any arrow count uses a symmetric 7-degree step.
- Mage RMB `Rift Nova`: 7 s cooldown, 1.35× attack damage in a 3.6 m base radius at the target or a forward fallback point. Expanding Void expands this radius. `Nova Mastery` multiplies ability damage by 1.25 and removes 0.6 s cooldown.
- Active abilities use a 0.2 s cast impact, class animation and `HeroAbilityEffect` rune rings, energy shards and light. They are blocked during basic attacks, dodge and cooldown. Final ability cooldown cannot fall below 2 s.
- HUD shows both active ability names, remaining cooldowns and independent fill bars. Title class cards and control hints describe RMB and E abilities.
- `HeroProgression` stores independent level, experience, pending choices and modifiers for each class during a run. New runs reset these run-based levels and cards.
- `HeroMetaProgression` stores independent persistent rank, current/total meta XP, kills, rooms and best depth for each class. Enemy and room rewards immediately grant equal meta XP and save the profile.
- Five persistent ranks require 80/150/220/300 XP for successive promotions. Rank 2 gives all classes +8% basic and ability damage; rank 3 gives Warrior +15 HP, Archer +2 m range or Mage +12 HP; rank 4 removes 0.4/0.35/0.5 s from their respective ability cooldowns; rank 5 gives +5% movement speed. Permanent and run modifiers stack.
- Persistent JSON uses `Application.persistentDataPath/meta-progression-v1.json`, atomic temporary-file replacement and `.corrupt` backup/recovery for invalid data. QA uses an isolated output-path profile, with an optional explicit shared path for restart tests.
- Title shows each selected class's rank, XP and unlocks; HUD includes the persistent rank; results include rank and meta XP earned during the run.
- Enemy XP rewards: Orc Guard 30, Orc Brute 45, Demon Caster 35 and Demon Brute 50; elite enemies award double. Room-clear bonus is `20 + 5 × (depth - 1)` XP. Excess XP carries into later levels.
- Level thresholds begin at 60 XP and grow by about 30%, rounded to 5 XP. Every level grants one mandatory three-card draft after the room is cleared.
- Every draft guarantees one class special: Warrior gains +0.20 m melee radius, Archer gains +20% projectile speed and +2 m range, Mage gains +0.45 m splash radius. These bonuses stack.
- Shared upgrades: +18% damage, +15 maximum HP with a 15 HP heal, +8% movement speed with faster dodge recovery, and 10% faster attack recovery. `Rift Fury` adds 12% basic and ability damage, `Rift Alacrity` multiplies ability cooldown by 0.88 with a 0.5 multiplier floor, and `Rift Siphon` heals 3 HP per kill. Multiplicative cooldown modifiers have safety floors.
- Upgrade state pauses play and keeps the room exit closed until a card is chosen by click or keys 1/2/3. HUD displays class, level, current/next-level XP and an XP bar.
- `CombatProjectile` supports hero/enemy ownership, direct hits, area damage, arrows, arcane bolts and fireballs. Opponent filtering prevents friendly fire.
- `HeroAppearance` switches articulated warrior/archer/mage rigs. Class visuals include hoods, bow, quiver, robe, staff, crystal and class-specific materials.
- `EnemyUnit` provides a shared enemy marker, archetype and display name for targeting, combat, UI and QA. Its idempotent elite promotion works before activation and on living enemies.
- Elite modifiers: 1.6× maximum HP, 1.25× damage, 1.1× speed and 0.9× windup. Elites have a slightly larger rig, animated gold crown/rune ring, `ELITE` display-name prefix and double XP.
- Elite generation starts at depth 2 with chance `min(35%, 4% + depth × 2.5%)`. The first enemy is guaranteed elite in a final room from depth 3.
- Elite attacks: Orc Guard follows up after 0.24 s for 65% damage; Orc Brute slams a 3.4 m area for 1.15× damage; Demon Brute slams 3.8 m for 1.2×; Demon Caster fires three projectiles at −10°/0°/+10° for 80% damage each.
- `DemonBrain` adds a ranged caster and heavy melee brute. Caster keeps distance, checks line of sight, telegraphs and fires; brute pursues and performs a slower heavy attack.
- Biome encounter composition: Overworld primarily Orc Guard/Brute, Nether mixed demons and orc brutes, End primarily Demon Caster/Brute. All archetypes scale with depth.
- Multi-room endless structure: locations contain 4, 5, 6, 7 and then at most 8 rooms. Ordinary rooms open a rising gate; only the final room builds a dimension portal.
- Encounter scaling: up to 6 enemies, increased health/damage/speed and shorter attack windup. Room transitions heal 15 HP and dimension transitions heal 30 HP.
- Expanded 27×27 arenas with seeded column layouts, tiles, rune circles, broken walls, rubble, torches, floating islands and biome-specific details.
- Detailed articulated voxel actors, bevelled geometry, staged class attacks, windup/hit/dodge animation and weapon trails.
- Multi-layer portal with independent rings, orbit runes, animated spiral surface, activation burst and entry gating.
- URP rendering polish: Bloom, Neutral Tonemapping, Color Adjustments, Vignette, 4× MSAA and 65 m shadow distance.
- Target lock works with every `EnemyUnit`: Q cycling, middle-mouse toggle, focus camera and target-aware attacks. Enemy name, numeric HP and health bar appear above the selected enemy only.
- Navigation is built before runtime enemies are activated. Inactive source templates no longer create agents before the first NavMesh exists.
- Inverted vertical camera input, selectable 30/60/120/144/240/unlimited FPS cap with vSync disabled, F9 counter and pull-forward camera deocclusion.
- Repeatable editor scene generator and isolated visual helpers: `BuildPrototype`, `PrototypeVisualUpgrade`, `PrototypeClassVisuals`.
- Windows release executable and launcher.
- QA-only accelerated room clearing, transitions, deterministic `riftelite` promotion, `riftgrant [HeroUpgradeId]` modifier grants and isolated meta-rank grants/resets in the inert-unless-invoked `QaPlaytest` runner. Upgrade grants use the normal `HeroProgression.GrantUpgrade` path.

## Verified in v0.14.0 — secondary variants and arena templates

- Title-screen keys 4/5 and two new buttons select the original or alternate E ability independently for Warrior, Archer and Mage. The choice is locked after the run starts, remains class-specific across in-app restarts and is reflected in the class description, HUD and `LEVEL START` telemetry in both languages.
- Warrior `Guard Pulse`: 9 s cooldown, 0.35 s telegraph, 3.2 m radius, 1.15× attack damage and a 12% maximum-HP heal. Archer `Power Shot`: 6 s cooldown, 0.25 s windup, one real projectile at 2.6× damage, 1.65× projectile speed and `AttackRange + 8 m`, without splash. Mage `Rift Storm`: 9 s cooldown, 0.45 s telegraph and three 3.2 m pulses 0.55 s apart, each dealing 0.7× attack damage.
- `ArenaTemplateBuilder` selects Citadel, Crossroads or Ring Court deterministically from the room seed. Crossroads and Ring Court add solid architectural layouts while preserving the centre route, exit and spawn points. Arena identity is included in `RUN READY`, `ROOM ENTERED` and telemetry.
- `QA/secondary-variants-round3`: 79/79 steps, 0 errors and 0 flagged frames. Guard Pulse dealt 28.8 damage and healed 14.4 HP; Power Shot dealt 46.8 damage with 44.55 m/s speed and 30 m range; Rift Storm landed three real hits of 23.8 damage each.
- `QA/secondary-defaults-variants-build`: 100/100 steps, 0 errors; the original Shield Charge, Arrow Rain and Rift Chain remain functional. `QA/secondary-variants-ru-round1`: 29/29 steps, 0 errors and 0 HUD problems at 1280×720 and 1600×900.
- `QA/arena-ring-court`: 41/41 steps, 0 errors, no hidden blockers or negative-scale objects; the next room correctly selected another template. `QA/regression-variants`: 87/87 steps, 0 errors and 0 HUD problems. Reviewed frames showed the expected small visual changes from the new architecture without stalls.
- `QA/dimensions-variants`: 388/388 steps, 0 errors, 0 QA warnings, 0 flagged frames and 0 movement stalls across 16 rooms and four locations. Collider audits report no hidden blockers or negative-scale objects; all reviewed dimension frames retain clear routes and readable HUD.
- `QA/boss-variants`: 62/62 steps, 0 errors and 0 movement stalls; all three phases, Fan/Ring attacks, rewards, portal and next-location transition passed. Two `SAME-AS-PREV` flags were reviewed as adjacent phase/relic presentation frames, not blank or stuck gameplay.
- `QA/sanctuary-variants`: 88/88 steps, 0 errors and 0 flagged frames. Repeated Sanctuary selection was rejected by both UI and gameplay logic; the boss restored the charge and the next location offered Sanctuary again. HUD audits report 0 problems at 1280×720 and 1600×900.
- `QA/fps-limit-variants`: 47/47 steps, 0 errors; every FPS option and both languages passed HUD audits at 1280×720 and 1600×900. Three `SAME-AS-PREV` flags were reviewed as expected static settings screens. `QA/fps-limit-variants-reload`: 8/8 steps, 0 errors; a separate process loaded and applied 144 FPS with vSync disabled. `QA/fps-counter-variants`: 19/19 steps, 0 errors; F9 showed, hid and restored the counter on title and in gameplay.
- Final `Builds/macOS/CubeRift-Variants.app`: strict build succeeded with 0 errors and 0 warnings. Audio files and existing play events remain verified; no new audio or manual-listening claim is added in this iteration.

## Verified in v0.13.0 — interactive arenas and run controls

- Settings now offer 30/60/120/144/240 FPS and unlimited. Unlimited maps to `Application.targetFrameRate = -1`, vSync stays disabled, legacy/missing values recover to 240, and the choice survives a separate-process restart. F9 shows/hides the FPS counter on the title screen and during play.
- Sanctuary is single-charge: after one selection its card is unavailable and direct gameplay selection is also rejected. Killing the location boss restores the charge once; the next location can use Sanctuary again.
- `DimensionBackdrop` gives Overworld, Nether and End distinct non-interactive distant scenery while preserving the seeded combat floor and routes.
- Two arena hazards use 1.15–1.45 s warnings, 0.36–0.44 s active pulses and 1.65–2.1 s recovery. In the final core run three pulses caused one player hit and one enemy hit; pulse counters stayed unchanged while paused.
- Destructible crystal caches have 48 HP, award eight visual shards and heal 4 HP once. They give no XP and do not complete a room. Melee and all three classes' real basic attacks can break them; the ranged hit volume now covers projectiles at approximately 1.29 m height.
- `QA/arenas-core-final`: 41/41 steps, 0 errors; `QA/arenas-ranged-props-round4`: 29/29, 0 errors; `QA/regression-final`: 87/87, 0 errors; `QA/boss-phases-final`: 62/62, 0 errors; `QA/fps-counter-final`: 19/19, 0 errors; `QA/sanctuary-cycle-final`: 88/88, 0 errors.
- `QA/arenas-dimensions-round3`: 388/388 steps, 0 errors and 0 QA warnings, with 16 rooms across four locations and a confirmed transition to depth 16. Overworld, Nether and End frames were reviewed across the dimension runs; HUD audits report 0 problems at 1280×720 and 1600×900, with no hidden blockers or negative-scale findings.
- FPS-option checks covered every limit, persistence after restart, legacy JSON and corrupt-JSON backup/recovery. The displayed counter was visually checked both hidden and visible. These are functional tests, not a hardware-independent FPS guarantee.
- Final `Builds/macOS/CubeRift-Arenas.app`: strict build succeeded, 114 MB and 0 errors. Its single warning is the Unity TextMeshPro package shader `TextMeshPro/Mobile/Distance Field` using deprecated `#pragma enable_d3d11_debug_symbols`; the package was not modified.
- Release-player verification: `QA/arenas-release-smoke` passed 19/19 steps and `QA/arenas-release-core` passed 41/41, both with 0 logged errors. F9 visibility, HUD, hazards, a real two-hit cache break with one 4 HP reward and the next-room transition were checked in the final app; all new sheets and the cited gameplay frame were reviewed. Accelerated room clears, boss damage and isolated prop placement remain QA setup rather than no-cheats combat-completion claims.

## Verified in v0.12.0 — routes, relics and settings

- Three real route choices: standard battle, Elite Hunt with two extra elite enemies and ×1.6 room XP, or Sanctuary with immediate 30% maximum-HP healing, a weakened next encounter and ×0.6 room XP. Elite/sanctuary boss HP modifiers are also applied.
- Five boss relics with verified live-stat effects, three-card post-boss drafts and a maximum of two active relics. FIFO replacement was verified across three boss rewards. Relics reset with the run; they are not persistent unlocks.
- Persistent RU/EN localisation and settings for music/SFX, camera sensitivity, fullscreen, reduced flashes and camera-shake preference. Settings work from title and pause; Back/Escape restore the caller screen. Corrupt JSON creates `.bak` and recovers to defaults without touching the real user profile in QA.
- Boss name/phases and relic glyphs are localised, including Cyrillic font coverage. F9 toggles the FPS overlay. Obsolete Unity object-search calls were replaced without changing target-selection rules; current compilation has 0 errors and 0 warnings.
- `QA/routes-current-regression-v2`: 87/87 steps, 0 errors, 210.0 average FPS. `QA/routes-current-boss`: 62/62, 0 errors, 205.4 average FPS. `QA/routes-current-ru-boss-v3`: 45/45, 0 errors, 150.0 average FPS. `QA/routes-current-settings`: 26/26, 0 errors. HUD audits report 0 problems at 1280×720 and 1600×900; Russian boss/relic frames were visually reviewed.
- Earlier same-feature regressions: secondary abilities 100/100 at 204.7 FPS, squads 31/31 at 169.7 FPS. Settings reload 10/10, pause settings 23/23 and corrupt-settings recovery 10/10 passed. Accelerated room/boss damage is QA setup, not a no-cheats completion claim.
- Final macOS `Builds/macOS/CubeRift-Routes.app`: strict build succeeded, 114 MB, 0 errors and 0 build warnings. `QA/routes-release-smoke`: 19/19 steps, 0 errors; F9 shows/hides the counter on title and in gameplay.

## Verified in v0.11.0 — coordinated enemy squads

- `Shield Support`: 90 HP, 12 damage and 3.6 m/s movement. It holds a 6–10 m position, channels for 0.75 s and grants a living ally within 8 m a 35-point shield for 4 s; cooldown is 9 s. Elites grant 45 shield. Death of the caster or target cancels the channel without granting the shield.
- `Flanker`: 80 HP, 16 damage and 6.8 m/s movement. A 0.55 s telegraph precedes a validated NavMeshAgent dash at 13 m/s, followed by a 4.5 s dash cooldown and 0.8 s recovery. There is no teleportation or movement through invalid paths.
- A room-local `EnemySpecialCoordinator` permits one special action at a time, adds a 0.35 s gap and releases ownership on completion, cancellation or death. Room transitions destroy the old coordinator rather than retaining static state.
- Support can enter suitable encounters from depth 2 and Flanker from depth 3, at most one of each per squad. Final-room Rift Warden spawning is unchanged. Base rewards are 40 XP for Support and 35 XP for Flanker, doubled for elites. The target HUD includes remaining shield.
- The upgrade draft now hides the combat HUD, removing the XP/title overlap while preserving the three-card draft and keyboard/click selection.
- `QA/squad-final`: 31/31 steps, 0 errors, 169.9 average FPS. Flanker dealt 16 damage; Support granted 35 shield; two hits absorbed 25 + 10 shield before further HP damage. Coordinator counters finished at started=2, released=2, rejected=2. All nine frames were reviewed and 0 magenta-like image flags were found.
- `QA/support-cancel-final`: 16/16 steps, 0 errors, 153.0 average FPS. Target death produced `SUPPORT SHIELD CANCEL`, released the coordinator and granted no shield. Upgrade HUD audits at 1280×720 report 0 problems. Earlier lifecycle and cleanup scenarios also confirmed 4 s shield expiry, dash cancellation on death and coordinator reset in the next room.
- `QA/secondary-squad-final`: 100/100 steps, 0 errors, 203.0 average FPS. `QA/regression-squad-final`: 81/81 steps at 1600×900, 0 errors, 190.7 average FPS, with 0 HUD problems at both 1600×900 and 1280×720. `QA/boss-squad-final`: 58/58 steps, 0 errors, 205.3 average FPS, including Fan, Ring, reward, portal and next-location checks.
- Final macOS `Builds/macOS/CubeRift-Squad.app`: strict build succeeded, 114 MB, 0 errors. The audio pool remains 27 clips; no new WAV files or manual-listening claim are added in this iteration.

## Verified in v0.10.0 — secondary abilities

- Warrior E `Shield Charge`: 7 s cooldown, 0.12 s windup, up to 4.25 m over 0.30 s, 1.6× attack damage once per enemy along the collision-resolved path.
- Archer E `Arrow Rain`: 8 s cooldown, 0.65 s telegraph, twelve visual arrows and one 2.1× damage application in a 2.75 m area.
- Mage E `Rift Chain`: 7 s cooldown, up to four unique targets, 5.5 m jump radius, 1.35× initial damage and 0.85 damage retention per jump.
- Shared `HeroSecondaryAbility` lifecycle, mutually exclusive combat actions, class/room resets, HUD cooldown rows and three original PCM WAV cues. Total project audio is 27 clips.
- Enemy colliders now use a dedicated layer excluded only from camera deocclusion. Combat queries still hit them; walls still pull the camera forward. Lock-on pitch is 26° for better close-range area/effect readability.
- `QA/secondary-final`: 100/100 steps, 0 errors, 203.1 average FPS. Real hits: Warrior 40 damage, Archer 37.8, Mage 45.9 then 39.0. Warrior traveled 2.33 m before contact; a repeated E during cooldown kept `secondary_uses=1`. Q+E and Mage E without Q were exercised with real Input System input.
- `QA/regression-secondary-final`: 81/81 steps at 1600×900, 0 errors, 207.5 average FPS. Current and 1280×720 HUD audits report 0 problems. Title, all classes, pause, upgrades, elite and combat frames were visually reviewed.
- `QA/boss-secondary-final`: 58/58 steps, 0 errors, 205.3 average FPS. Fan, Ring, reward, upgrade, portal and next-dimension frames were visually reviewed.
- Final macOS `Builds/macOS/CubeRift-Abilities.app`: strict build succeeded, 114 MB, 0 errors. Audio files and play events are verified; no manual listening claim. Accelerated boss damage remains phase setup, not a no-cheats combat-clear claim.

## Verified in v0.9.0 — Rift Warden

- Final rooms spawn a unique three-phase Rift Warden with scaled HP/damage, Cleave, Slam, Aimed Shot, Fan and Ring attacks, 0.60–1.00 s telegraphs and at least 0.55 s recovery.
- Original crown/horns/pauldrons/crystal/greatblade silhouette, dimension palettes, independent boss HUD, boss music and five new boss audio clips. Total project audio is 24 WAV clips.
- Boss death grants 300 base XP plus depth scaling and 25% maximum-HP healing, then preserves ordinary room rewards and upgrade gating before portal entry.
- Fixed stale `DemonBrain`/`OrcBrain` Health subscriptions on destroyed components; the original death-callback failure was reproduced, diagnosed and rerun successfully.
- `QA/boss-preview-round3`: 58/58 steps, 0 errors, 203.4 average FPS, all three phases, real hero projectile damage, boss damage to player, Fan/Ring frames, reward, upgrades, portal and next dimension.
- `QA/boss-warrior-combat-round3`: real Input System movement, LMB sword hit, RMB Whirlwind hit, Space dodge, Slam and Cleave damage; 0 errors. The reported stationary contact is the expected boss capsule during melee, confirmed by a near audit; decorative shards intentionally have no colliders.
- `QA/boss-natural-route-1600`: 60/60 steps, 0 errors, ordinary rooms 1–4 without `-bossStart`, natural 725 HP boss, reward and next location; HUD and upgrade audits at 1600×900 report 0 problems.
- `QA/regression-boss-preview`: 81/81 steps, 0 errors, 206.9 average FPS. Title, all classes, pause, upgrades, elite, room transition and combat sheets were visually reviewed.
- Final macOS `Builds/macOS/CubeRift-Boss.app`: strict build succeeded, 113 MB, 0 errors. `QA/final-regression` passed 81/81 steps at 196.4 average FPS and `QA/final-boss` passed 58/58 at 203.8 average FPS, both with 0 logged errors; final sheets and cited boss/reward/transition frames were visually reviewed.
- Audio files and play events are verified; no manual listening claim. Accelerated boss damage is phase setup, not a no-cheats combat-clear claim.

## Verified in v0.8.0

- A real first room awarded Warrior 30 + 30 + 20 = 80 meta XP and rank 2. The saved JSON contained Warrior rank 2, 80 total XP, 2 kills and 1 room while Archer and Mage remained rank 1.
- A separate application process loaded that profile without recovery: Warrior 2:0, Archer 1:0, Mage 1:0. The first post-restart sword hit dealt 27 damage, reducing the Orc from 100 to 73 HP.
- Rank-4 Warrior: 27 basic damage, 135 HP, 43.2 Whirlwind damage and 5.6 s cooldown; both Orcs took 43.2. Rank-4 Archer: 19.4 damage, 24 m range and 4.65 s cooldown. Rank-5 Mage: 36.7 damage, 97 HP, 5.46 m/s movement, 49.6 Nova damage and 6.5 s cooldown.
- Permanent/run stacking: rank-4 Warrior plus Rift Fury, Rift Alacrity and Cyclone Mastery produced 30.2 basic damage, 48.4 Whirlwind damage, 3.75 m radius and 4.38 s cooldown. Both Orcs took 48.4 damage.
- Corrupt JSON was backed up and recovered with `recovered=1`; all meta scenarios completed with `errors_logged=0`. The real player profile is not touched by QA runs.
- Modifier/mastery regressions completed with `errors_logged=0`: two Fury stacks still give 31.4 basic and 50.2 Whirlwind damage before the legitimate room-clear rank-up; Alacrity gives 4.65 s, Warrior mastery 40 damage at 3.75 m/5.5 s, Archer mastery seven arrows at 4.6 s, and Mage mastery 57.4 damage at 6.4 s.
- `warrior-combat`, `warrior-ability`, `mage-chain` and `elite-orc` regressions passed. Base sword hits remain 100 → 75 → 50 → 25, base Whirlwind remains 40 damage/6 s, and Mage clears four rooms and enters location 2 room 1/5.
- HUD audits at 1280×720 and 1600×900 report 0 problems, including maximum-rank title text and three-line defeat results. The result-button overlap found during final QA was corrected and the same defeat scenario was rerun successfully.
- Final Windows v0.8.0 build: succeeded, 0 errors and 0 build warnings; executable about 97 MB before compression.

## Verified in v0.7.0

- Two `Rift Fury` stacks raise Warrior basic damage to 31.4 and Whirlwind damage to 50.2. Two `Rift Alacrity` stacks reduce its cooldown from 6 to 4.65 seconds. Two `Rift Siphon` stacks heal 6 HP per kill: player HP 60 → 66 → 72.
- `Cyclone Mastery`: Whirlwind has a 3.75 m radius and 5.5 s cooldown; both Orcs take 40 damage, HP 100 → 60.
- `Volley Mastery`: Fan Volley fires seven arrows in a symmetric 42-degree spread at 29.7 m/s with a 4.6 s cooldown. Three hits reduce the target from 100 to 85.6, 71.2 and 56.8 HP.
- `Nova Mastery`: Rift Nova has a 6.4 s cooldown and deals 57.4 damage, reducing the Orc from 100 to 42.6 HP.
- A real three-card draft offered `WIDE ARC | RIFT SIPHON | RIFT FURY`; choosing card 3 applied Rift Fury. All new mastery/modifier scenarios completed with `errors_logged=0`.
- Regression scenarios `warrior-combat`, `warrior-ability`, `mage-chain` and `elite-orc` completed with `errors_logged=0`.
- HUD audits at 1280×720 and 1600×900 report 0 problems. Modifier combat, seven-arrow volley and Nova effects were visually reviewed.
- Final Windows v0.7.0 build: succeeded, 0 errors and 0 build warnings; executable about 97 MB before compression.

## Verified in v0.6.0

- Elite Orc Guard: 100 → 160 HP, 25 damage primary strike and 16.25 damage follow-up. A second promotion is rejected without stacking. Reward is 60 XP instead of 30.
- Elite Orc Brute: depth-2 test has 251 HP and lands a 38.3 damage slam in a 3.4 m radius. Elite Demon Brute has 450 HP at depth 5 and lands a 49.5 damage slam in a 3.8 m radius.
- Elite Demon Caster: 213 HP at depth 5; triple cast spawns three projectiles with 19.8 damage each. The central projectile hits the player for 19.8.
- Automatic final-room generation produces elite Orc Guard and Demon Caster before activation without runtime errors. Portal transition and the next End/Nether encounter complete normally.
- `elite-orc`, `elite-brute`, `elite-demon`, `defeat-hud`, normal `warrior-combat` and full `mage-chain` all finish with `errors_logged=0`; QA-step errors were also checked and eliminated.
- Warrior melee regression remains 100 → 75 → 50 → 25. Mage completes four upgrades, the final portal and location 2 room 1/5.
- HUD checks at 1280×720 and 1600×900 report 0 problems. Elite crowns, rings, target labels and combat effects were visually reviewed.
- Final Windows build: succeeded, 0 errors and 0 build warnings.

## Verified in v0.5.0

- Warrior Whirlwind hits both initial Orcs for 40 damage each: HP 100 → 60. Its cooldown is 6 s and a second RMB press during recovery does not increase the use count.
- Archer Fan Volley spawns five real arrows in a 28-degree spread at 29.7 m/s. Three arrows hit the focused Orc: HP 100 → 85.6 → 71.2 → 56.8. Its cooldown is 5 s.
- Mage Rift Nova hits the focused Orc for 45.9 damage: HP 100 → 54.1. Its cooldown is 7 s and its 3.6 m base radius is visible in the reviewed effect frame.
- RMB cooldown text and fill remain readable at 1280×720 and 1600×900 with 0 HUD problems. Class title descriptions and control hints were reviewed visually.
- Warrior basic melee regression: Orc HP 100 → 75 → 50 → 25. Mage full-location regression: all four upgrades, portal entry and End room 1/5 complete with `errors_logged=0`.
- Warrior, Archer and Mage each complete the first location through rooms 1/4, 2/4, 3/4 and 4/4, choose upgrades, open the final portal and enter location 2, room 1/5. Each reaches level 5.
- Archer real-input hits: Orc HP 100 → 82 → 64 → 46. Mage real-input hits: 34 damage to the main target and a nearby second Orc in the same blast; repeated hits correctly reduce HP and kill.
- Class upgrades affect live combat: Warrior melee radius 1.25 → 1.45 m; Archer arrow speed 27 → 32.4 m/s and range 22 → 24 m; Mage splash radius 2.15 → 2.60 m. Mage Power increases real hit damage from 34 to 40.12.
- Shared upgrades verified in play: maximum HP 120 → 135, movement speed 5.50 → 5.94 m/s, Warrior attack recovery 0.42 → 0.38 s.
- Stacking verified: four Wide Arc choices produce 2.05 m melee radius; four Expanding Void choices produce 3.95 m splash radius.
- Exit gating verified: exit count remains 0 during Upgrade and becomes 1 in RiftOpen after selection.
- Demon Caster fireball: Player HP reduced by 20. Demon Brute melee: Player HP reduced by 33. Both use NavMesh and show no runtime errors.
- Focus cycle verified as DemonBrute → DemonCaster → None → DemonBrute; enemy display names update correctly.
- Nether and End generation, enemy composition and portal transitions checked visually and in logs.
- HUD audits at 1280×720 and 1600×900: 0 overflow, offscreen or overlap problems. Upgrade drafts and class combat frames were reviewed visually.
- `warrior-combat`, `archer-combat`, `mage-combat`, progression/special-combat scenarios, all class chains, `demon-combat` and `warrior-swift` completed with `errors_logged=0`.

## Earlier stability baseline

- `v0.2.0` soak test, seed `240511`: 38 rooms completed, depth 1–39, locations with 4–8 rooms and six dimension transitions. No logged QA errors.
- Real movement into an active portal, dodge invulnerability, defeat, retry, return to menu and inverted camera were verified in previous stages.

## Known limitations

- Rooms are seeded combat arenas with a route choice between sequential rooms, not a branching procedural dungeon map.
- Persistent class ranks, meta progression and settings are implemented. Five run-based boss relics exist, but broader loot drops, an unlock tree and saving/resuming the active run are not implemented yet.
- Two selectable variants of the secondary ability per class are implemented. Full input rebinding and full gamepad navigation are still pending.
- Camera-shake preference is saved, but there are currently no gameplay camera-shake sources. Audio files and play events are verified; human listening and balance review remain pending.
- FPS limits of 30/60/120/144/240 and unlimited are caps, not hardware-independent performance guarantees.
- Three deterministic arena templates are implemented. Dimension backdrops remain non-interactive scenery; playable safe islands remain future work.
- Two unused template packages remain (`collab-proxy`, `multiplayer.center`); they do not block the build.
- Enemy windup/recovery intentionally appears stationary in telemetry; this is not a navigation stall.

## Next

1. Playable safe islands and optional hit-stop/camera feedback with accessibility settings.
2. Broader instant loot, a room map/challenge route and saving the active run with relics.
3. Full remapping/gamepad navigation, effect-quality options and manual listening/balance review.
4. Long-run memory/performance profiling and a current verified Windows build.
