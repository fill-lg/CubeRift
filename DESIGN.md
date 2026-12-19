# CubeRift — prototype design

## Playable target

A third-person voxel action-roguelike prototype. The player selects Warrior, Archer or Mage, fights autonomous enemy squads and clears 4–8 arenas per location. Ordinary rooms open a gate; the final room opens a portal to another dimension. This sprint adds persistent per-class ranks, permanent bonuses and isolated atomic save recovery on top of the existing run builds, active abilities and elite enemies.

## Reference target

References are stored outside `Assets/` and are not shipped.

- `Reference/Target/minecraft-dungeons-02.jpg`: voxel materials remain visible on every architectural piece; stepped silhouettes, dense modular trim and a dark void separate the playable island from the distance.
- `Reference/Target/hades-01.jpg`: combat readability comes from a restrained floor, large value-separated actors, a few bright landmarks and short effects rather than uniform bloom.
- `Reference/Target/death-s-door-01.jpg` and `tunic-03.jpg`: near-edge decoration and varied silhouettes make compact arenas feel authored.
- Earlier `portal-knights`, `trove` and `risk-of-rain-2` frames remain useful for third-person scale and voxel shape language.
- UI capture: `fetch_ui_refs.py` was attempted, but interfaceingame.com was unreachable; Game UI Database also rejected automated access. The full-size Hades gameplay HUD above is the verified UI reference. Upgrade cards use its clear icon/name/level hierarchy without copying artwork.

## Visual sprint: what the player's camera needs

| Layer | Concrete content for CubeRift | Search / decision |
| --- | --- | --- |
| Sky / far | Cool mist and sparse floating ruins in Overworld; hot red haze in Nether; near-black violet void in End. Distant islands need silhouettes and occasional crystals, not extra visual noise. | Existing seeded distant islands and fog retained; tuned per dimension, no HDRI required for the stylized indoor/void setting. |
| Large forms | Individually readable stone floor tiles, substantial walls, stepped column bases/caps and an unmistakable exit arch. | Existing procedural modular kit; compare Minecraft Dungeons 02. Add UVs and stone/grass surface response rather than replacing the voxel construction. |
| Near detail | Moss clumps, small flowers, chipped rubble and inset floor runes in Overworld; basalt clusters and lava seams in Nether; asymmetrical floating crystals in End. | Existing seeded plants/rubble/basalt/shards retained and redistributed away from combat focus. Search ambientCG `Rock`, `Ground`, `moss`, `basalt` for surface cues. |
| Surfaces | Muted, tileable stone with shallow normal detail; softer organic floor in Overworld; dark rough rock in Nether; pale worn mineral in End. Textures must not erase the per-tile colour rhythm. | Candidates: ambientCG Rock064, Rock063, Rock058 and Ground111/110/109, CC0, 1K. Preview before downloading archives; sRGB colour, linear normal/data maps. |
| Actors | Existing Warrior/Archer/Mage, orc and demon rigs, with clearer team/value separation and no realistic texture pasted onto stylized skin/armour. | Project already owns original rigs and animation. Search shipped-game frames for proportions/readability; no external character replacement in this sprint. |
| VFX / sound | Small cyan/amber/violet accents, readable attack trails, three musical identities and three ambient beds, concise combat cues. | Existing portal/trail/ability VFX retained; original seeded WAV synthesis by the audio workstream. Icons are original transparent Pillow drawings, not extracted game art. |

### Visual constraints

Keep the voxel silhouettes and seeded gameplay geometry. Texture scale follows a unit cube, so long walls do not become giant stretched rock photographs. Reserve emissive materials for runes, crystals, lava and attacks. Bloom must remain below the point where enemy silhouettes or HUD text disappear. First finish and inspect one Overworld room, then apply the same rules to Nether and End.

### Visual direction

Overworld uses mossy green blockwork, amber inlays, cool stone and cyan crystals. Nether uses red rock, dark basalt and hot orange accents. End uses violet stone, pale tiles and cold crystals. Modular bevelled cubes retain the voxel style while catching highlights.

Warrior uses indigo/steel armour, amber trim, a plume, cape and sword. Archer uses a green hood, leather armour, bow and quiver. Mage uses a violet robe, hood and crystal staff. Orcs use green skin, dark plate and rust-red weapons. Demon Caster uses violet skin, wings and a magical staff; Demon Brute uses red skin, heavy armour, horns and an oversized cleaver. Shield Support uses a cyan projector/antenna silhouette, while Flanker uses dark armour, coral blades and a scarf. The portal combines stone/metal rings, cyan-violet runes, particles and a spiral rift.

### Squad visual comparison, v0.11

`QA/squad-final/reference-comparison.jpg` compares reviewed squad frames with Hades, Minecraft Dungeons and Death's Door. The new cyan/coral roles and ground telegraphs remain readable and no magenta shader artefacts were found, but three gaps remain explicit: CubeRift arenas repeat floor/wall modules more visibly; near-edge authored props and material variation are sparser; lighting and combat VFX have less depth and hierarchy than the shipped-game references. These are follow-up visual/interactive-arena tasks, not a claim of reference-level production art.

## Pillars

1. Responsive movement and three distinct combat rhythms: melee, precise ranged shots and slower area magic.
2. Readable enemy intent: approach, positioning, wind-up, strike or projectile, recovery.
3. A multi-room run with meaningful location milestones, not a portal after every fight.
4. Run-based builds through guaranteed class upgrades and complementary shared modifiers.
5. Persistent per-class advancement that preserves class identity and stacks predictably with run builds.
6. Gradual difficulty scaling and reproducible encounter seeds.
7. Shared combat/targeting interfaces that support additional classes and enemy archetypes.

## Class targets

| Class | HP | Speed | Damage | Attack | Class upgrade |
| --- | ---: | ---: | ---: | --- | --- |
| Warrior | 120 | 5.5 m/s | 25 | 0.42 s melee cycle, active hit at 0.16 s | +0.20 m strike radius |
| Archer | 90 | 5.9 m/s | 18 | 27 m/s arrow, 22 m range, 0.44 s cycle | +20% arrow speed, +2 m range |
| Mage | 85 | 5.2 m/s | 34 | 17 m/s bolt, 18 m range, 2.15 m splash, 0.72 s cycle | +0.45 m splash radius |

All classes share camera-relative movement, acceleration 35 m/s², rotation 720°/s and a 0.25 s dodge with cooldown. Selection is made on the title screen by buttons or keys 1/2/3 and is retained across scene restarts within the application session.

## Active abilities

- Warrior `Whirlwind`: RMB, 6 s cooldown, 40 base damage to every enemy within 3.4 m. Wide Arc also expands the ability radius. `Cyclone Mastery` adds 0.35 m radius and removes 0.5 s cooldown.
- Archer `Fan Volley`: RMB, 5 s cooldown, five real arrows in a 28-degree spread. Each arrow deals 14.4 base damage at 29.7 m/s and uses the hero's upgraded range and projectile speed. `Volley Mastery` adds two arrows and removes 0.4 s cooldown; a 7-degree step keeps every arrow count symmetric.
- Mage `Rift Nova`: RMB, 7 s cooldown, 45.9 base damage in a 3.6 m radius at the focused target or a forward fallback point. Expanding Void also expands the nova. `Nova Mastery` multiplies ability damage by 1.25 and removes 0.6 s cooldown.
- Abilities have a 0.2 s cast impact, use class animations and procedural rune-ring/shard effects, and cannot overlap a basic attack or dodge.
- Warrior E `Shield Charge`: 7 s cooldown, 0.12 s windup and a collision-resolved 4.25 m rush over 0.30 s. Each enemy along the path takes 1.6× attack damage once per cast; target-assisted facing reaches 7.5 m.
- Archer E (`Arrow Rain`) has an 8 s cooldown. After a 0.48 s warning, twelve arrows descend over 0.36 s. The target point leads motion by 0.34 s, capped at 1.5 m. Enemies in the 2.75 m area take 2.1× attack damage once.
- Mage E `Rift Chain`: 7 s cooldown, up to four unique targets with 5.5 m jumps. The first hit deals 1.35× attack damage and each subsequent jump retains 85% of the previous hit's damage.
- E abilities have independent cooldowns, cast lifecycles and class-specific effects/sounds. They are blocked by basic attacks, RMB abilities and dodge, reset safely on class changes and are cancelled during room transitions.
- Title-screen keys 4/5 or the corresponding buttons select one of two E variants independently for each class before a run. The selection is locked after starting and persists across in-app scene restarts; class descriptions, HUD and run telemetry identify the active variant.
- Warrior alternate E `Guard Pulse`: 9 s cooldown, 0.35 s telegraph, 3.2 m radius, 1.15× attack damage and healing equal to 12% of maximum HP.
- Archer alternate E `Power Shot`: 6 s cooldown and 0.25 s windup, firing one real non-splash projectile for 2.6× attack damage at 1.65× projectile speed with `AttackRange + 8 m` range.
- Mage alternate E `Rift Storm`: 9 s cooldown, 0.45 s telegraph and three 3.2 m pulses at 0.55 s intervals, each dealing 0.7× attack damage. Temporary effects are cleaned up on completion and cancellation.
- RMB ability cooldowns are independent of basic attack recovery and dodge. Damage upgrades modify ability damage; attack-speed upgrades do not shorten active cooldowns. `Rift Alacrity`, persistent rank perks and mastery reductions affect RMB cooldowns, with a final 2 s minimum.
- HUD shows both ability names, remaining cooldowns and separate fill bars.

## Run progression

- Enemy rewards: Orc Guard 30 XP, Orc Brute 45 XP, Demon Caster 35 XP, Demon Brute 50 XP. Elites award twice the archetype reward.
- Room-clear reward: `20 + 5 × (depth - 1)` XP. Experience beyond a threshold carries forward.
- Level 2 costs 60 XP; later thresholds grow by about 30%, rounded to a multiple of 5.
- Each level grants one choice from three cards after clearing the current room. The first card is always the class special; the other two are sampled from shared upgrades without replacement within that draft.
- Shared upgrades: +18% damage, +15 maximum HP plus 15 healing, +8% movement speed with shorter dodge cooldown, and 10% faster attack recovery. Additional cards provide `Rift Fury` (+12% basic and ability damage), `Rift Alacrity` (0.88× ability cooldown, 0.5 multiplier floor) and `Rift Siphon` (3 HP per kill).
- Upgrades stack. Cooldown reduction is clamped to preserve playable attack, dodge and ability timing.
- The upgrade state pauses gameplay and hides the combat HUD. The gate or portal stays closed until every pending choice for that draft is resolved by click or keys 1/2/3.
- Class run states are independent and reset for a new run. Permanent rank modifiers are applied separately.

## Routes, boss relics and settings

- After an ordinary room, the player chooses Battle, Elite Hunt or Sanctuary before entering the gate. Battle keeps standard encounter/reward rules. Elite Hunt adds one opponent up to the cap of eight. The Ash Chieftain leads the elite squad. Room XP is multiplied by 1.6. A final-room boss instead receives 25% more HP. Sanctuary immediately restores 30% maximum HP, then creates one weakened enemy or a boss with 15% less HP and multiplies room XP by 0.6. Sanctuary has one charge: both its card and direct selection are rejected after use, and killing the location boss restores one charge once.
- Boss rewards offer three of five run relics. Bloodedge Cube adds 8% basic/RMB/E damage; Rift Amplifier adds 20% RMB damage; Warden Heart adds 12% base maximum HP and heals the gained amount; Windstep Prism adds 10% movement speed; Rift Reach adds 0.35 m RMB radius, or two Fan Volley arrows for Archer. At most two are active, and a third choice replaces the oldest acquired relic (FIFO). These are run-based effects, not persistent unlocks.
- `GameSettings` keeps a version 1 profile for RU/EN, music, effects, mute, camera sensitivity and inversion, shake, fullscreen, reduced flashes, damage numbers, the FPS counter, frame rate limit and keyboard bindings. Missing new fields retain the original behavior. A corrupt file is backed up before defaults are restored. Selecting a limit disables vSync and sets 30, 60, 120, 144, 240 or -1 for unlimited. The default is 240.
- Slider changes affect the game immediately. The profile is written after 250 ms of inactivity or when leaving the overlay. QA uses a separate directory and forces listener volume to zero even while testing mute and reset. Camera and audio components consume settings independently. The 0.25×–3× camera multiplier and vertical inversion apply while free-looking. Target lock still faces the enemy.
- The main reset keeps language, window mode and keyboard layout. Resetting the 17 bindings is a separate action. Both resets require a second press within four seconds. A conflicting key can be pressed twice to swap the two actions, or Esc cancels the edit. The prompts in the title screen, class selection, HUD, map and gate activities follow the active layout.
- Localisation covers title, pause, settings, results, upgrades, routes, relics and boss HUD. The reduced-flashes option softens bloom and bright combat effects and suppresses chest particles while retaining attack warnings. Mouse controls, confirmation and menu keys remain fixed. Full gamepad navigation is pending. A run can resume at a room checkpoint.

## Interactive arenas and dimension backdrops

- `DimensionBackdrop` adds non-interactive dimensional silhouettes beyond the playable arena: ruined gateways and floating islands in Overworld, basalt clusters and fortress forms in Nether, and crystal islands in End. These pieces are visual scenery, not claimed safe gameplay islands.
- Each combat room owns two hazard zones. A 1.15–1.45 s warning precedes a 0.36–0.44 s active pulse, followed by 1.65–2.1 s recovery. A pulse can damage the player and enemies once per target; pausing freezes the cycle.
- Up to three crystal caches use 48 HP and a 1.45 m hit volume that covers horizontal hero projectiles. Breaking one awards eight visual shards and a one-time 4 HP heal, clamped by maximum HP. Basic attacks and class abilities can target `EnemyUnit` or `DestructibleProp`; caches award no XP, do not count as enemies and cannot complete a room.
- Hazards and cache placement remain inside the seeded arena assembly. Decorative background and actor meshes do not require individual collision when their root gameplay collider or non-interactive role already covers their purpose.
- `ArenaTemplateBuilder` deterministically selects one of three layouts from the unsigned room seed: Citadel retains the original columns, Crossroads adds 34 solid architectural pieces and Ring Court adds 72. The centre route, exit and spawn points stay clear. Arena identity appears in room logs and telemetry.

## Persistent class progression

- Each class owns rank, current and total meta XP, kills, cleared rooms and best depth. Enemy and room rewards grant an equal amount of run XP and persistent meta XP to the active class.
- Rank 2 costs 80 XP and gives all classes +8% basic and ability damage. Rank 3 costs another 150 XP and gives Warrior +15 HP, Archer +2 m attack range or Mage +12 HP. Rank 4 costs another 220 XP and removes 0.4 s from Whirlwind, 0.35 s from Fan Volley or 0.5 s from Rift Nova cooldown. Rank 5 costs another 300 XP and gives +5% movement speed.
- Maximum rank requires 750 total meta XP. Current-rank progress displays as maxed, while total XP continues accumulating.
- Permanent modifiers and run modifiers feed the same live-stat calculation. The rank-2 damage bonus also modifies ability damage.
- Saves occur immediately after every reward. The normal file is `Application.persistentDataPath/meta-progression-v1.json`; a temporary file and `File.Replace` make replacement atomic. Invalid JSON is copied to `.corrupt` before a fresh rank-1 profile is saved.
- QA never uses the normal player profile: its default save lives under `-qaOut`, and `-qaMetaSave` permits a deliberate shared file for cross-process restart tests.
- Title shows rank, current-rank XP, unlocked and next perks. HUD shows rank alongside run level. Results show rank and meta XP earned in that run.

## Enemy targets

- Orc Guard: baseline pursuit and telegraphed melee attack. Elite adds a 0.24 s follow-up for 65% damage.
- Orc Brute: more health and damage, slightly slower heavy variant. Elite replaces its directional hit with a 3.4 m ground slam for 1.15× damage.
- Demon Caster: projectile attack, prefers range, retreats when pressured and checks walls for line of sight. Elite fires three projectiles at −10°/0°/+10°, each for 80% damage.
- Demon Brute: high health and damage, slow pursuit, long windup and close-range strike. Elite uses a 3.8 m ground slam for 1.2× damage.
- Shield Support: 90 HP, 12 damage, 3.6 m/s movement and 6–10 m preferred range. After a 0.75 s channel it grants a living ally within 8 m a 35-point shield for 4 s, with a 9 s cooldown; elites grant 45. Caster/target death cancels the channel. Base reward is 40 XP.
- Flanker: 80 HP, 16 damage and 6.8 m/s movement. It validates a flank route with NavMesh sampling/path queries, telegraphs for 0.55 s, then dashes through the NavMeshAgent at 13 m/s. Dash cooldown is 4.5 s and recovery is 0.8 s. Base reward is 35 XP.
- A room-local `EnemySpecialCoordinator` allows one Support channel or Flanker dash at a time and inserts a 0.35 s gap. Completion, cancellation and death release the action; room transitions reset coordination. Support enters suitable squads from depth 2 and Flanker from depth 3, at most one of each, without replacing the Rift Warden.
- `Health.CurrentShield` absorbs damage before HP and expires independently of caster lifetime. The target display shows remaining shield; elite XP remains double the archetype reward.
- All elites receive 1.6× HP, 1.25× damage, 1.1× speed and 0.9× windup. Promotion is idempotent and safe before `Awake` or on a live enemy. Gold crown, rune ring, larger rig and `ELITE` prefix communicate the variant; XP is doubled.
- Elite chance begins at depth 2 and is `min(35%, 4% + depth × 2.5%)`. Final rooms contain a single boss.

Overworld is primarily orcs with occasional casters in deeper rooms. Nether mixes both demon types and orc brutes. End emphasizes casters and demon brutes. Difficulty modifies health, damage, speed and windup without removing attack readability.

## Economy and run summary

- Forging and Vitality each cost 55 gold. A potion costs 15. The first three standard rooms on seed 15122026 give 56 gold before optional rewards. Adding the regular chest and trial cache gives 101. A successful unstable room or an altar trade raises the balance to 116.
- X at the first open gate in each location toggles an optional risk. Enemy attacks in room two deal 25% more damage. A completed room grants 15 extra gold once. Enemy damage is modified before shield absorption. Environmental damage and health costs keep their normal amounts.
- RunRecord stores the chosen target depth, successful risks, kill and boss counts, basic strikes, effective highest single critical HP loss and distinct collected relics. The v2 checkpoint carries the record alongside elapsed time and meta XP. Previous v2 runs recover their active relics and known boss wins with a partial-history notice.

## Optional gate events

- The ordinary chest to the right of the second gate pays up to 25 gold. The run claims a depth once and records the balance before showing the receipt. The displayed delta is limited by the wallet cap of 99,999. A separate four-second card leaves the rune timer and vendor offers visible. It uses scaled gameplay time, and restoring an open chest does not replay the reward or particles.

- In room two, C starts a ten-second run through three seals. The open gate remains usable. Only RiftOpen advances the timer. Finding all seals unlocks a separate 20-gold cache until departure. An expired trial can be retried.
- The camp before a boss offers a single heal of up to 30% maximum HP with H or one potion with J. Failed attempts preserve the choice.
- The v2 checkpoint stores the last depth for each of trial completion, cache collection and camp use. An interrupted attempt resets. All new fields default to zero in older v2 saves.
- On non-final Elite Hunt routes, an Ash Chieftain replaces one brute slot. A locked lane warns of a single-hit wave. The windup shortens from 1.25 seconds to one second below half health. The bounty is 32 gold.

## Final encounters

- A final room spawns the Infernal Colossus in Nether or the Rift Warden elsewhere. Base HP is `620 + 35 × (depth - 1) + 140 × (location - 1)`; the natural depth-4 first boss has 725 HP.
- Phase 1 is above 65% HP, phase 2 spans 30–65%, and phase 3 is below 30%. Large hits pass through every intermediate phase without skipping rewards.
- Warden attacks use 0.60–1.00 s telegraphs and at least 0.55 s recovery: Cleave, a 3.9 m Slam, Aimed Shot, a five-projectile Fan, then a seven-projectile Fan and sixteen-projectile Ring in later phases.
- The Colossus alternates conventional attacks with eruptions at locked positions. Each phase adds a potential vent, up to three. A 1.7 m boundary surrounds each danger zone. Eruptions allow 1.55, 1.35 and 1.20 seconds of warning by phase, deal damage once per cast and stop on death.
- `BossVisualBuilder` gives the Warden a crown, visor and greatblade, and the Colossus a furnace, exhaust stacks and hammer. The Warden’s glowing inlays shift from the world palette to violet and then to orange as phases change. A single top-center health bar shows HP and phase. A diamond marks target lock. The bar disappears on death and outside the encounter.
- Boss music crossfades with dimension music. Phase, slam, volley and death cues are separate original clips.
- Death grants `300 + 25 × (depth - 1)` XP and heals 25% of maximum HP once. Normal room-clear XP and all pending upgrade drafts still apply before the portal opens.
- `DemonBrain` and `OrcBrain` unsubscribe from Health events on destruction, preventing replaced AI from intercepting boss death callbacks.

## Controls and feel targets

The following are defaults. Keyboard controls can be remapped from the title or pause menu. Menu navigation remains available during the run.

- A combat command can be queued during the last 0.14 s of the preceding action. Dodge, menus and room changes clear the pending command.
- Ordinary enemy melee contacts within 0.18 s of the first contact cost at most the strongest hit. If a stronger hit arrives second, only the difference applies. Boss attacks, projectiles and arena hazards are independent.

- WASD: camera-relative movement.
- Move the mouse to orbit the camera. Vertical inversion is optional.
- Left mouse: class basic attack.
- Right mouse: primary class active ability with an independent cooldown.
- E: selected secondary class ability with an independent cooldown.
- 4/5 on title: select the original/alternate E variant for the active class.
- F9 toggles the saved FPS overlay and keeps the settings switch in sync.
- Space: dodge with a short cooldown.
- Q: cycle living enemies within 18 m; clear after the last unselected target.
- Middle mouse: toggle the nearest target.
- Esc: pause/resume.
- Enter activates the focused menu action. A valid checkpoint makes Continue the default. Starting a new run explicitly replaces the previous checkpoint.
- R restarts from pause or results. The settings overlay consumes gameplay and restart shortcuts until it closes.
- 1/2/3 on title: select Warrior/Archer/Mage.
- 1/2/3 on upgrade screen: select the corresponding card.

## Current run loop

1. `RiftRunController` derives a room seed from the run seed, depth and location.
2. Location 1 contains 4 rooms. Each new location adds one room up to the cap of 8.
3. Each arena uses a 27×27 foundation, rune pattern and biome details. Its room seed selects Citadel, Crossroads or Ring Court architecture without blocking the centre route, exit or spawn points.
4. Early encounters contain 2–3 enemies; later encounters contain up to 6. Archetype composition depends on the dimension.
5. Enemy deaths and room completion award run XP and immediately saved persistent meta XP. Level-ups queue upgrade choices.
6. If a level was gained, clearing the room opens the upgrade draft. Selection applies modifiers immediately. After an ordinary room the player also chooses the next route; only then does the exit open.
7. Clearing an ordinary room activates a rising gate after pending upgrades and route selection. Only the final room contains a portal. Boss death opens a three-card relic draft before the portal can be used.
8. Gate entry advances to the next room and heals 15 HP. Portal entry advances to room 1 of the next location, heals 30 HP and selects a different dimension.
9. Transitions clear old actors, rebuild the arena and NavMesh, then activate and configure the new encounter. The selected hero, run depth, health, class level, XP and upgrades are preserved; persistent rank stats remain applied; target lock and camera reset.

A `-runSeed N` command-line argument supports repeatable QA runs. Dimension selection intentionally does not repeat the immediately previous dimension.

## Architecture

Unity 6000.6.12f1, Universal Render Pipeline, Input System, Cinemachine, AI Navigation, uGUI/TextMeshPro. Assembly definitions separate runtime, editor and QA code.

`RiftRunController` owns room identity, seeded assembly, difficulty, elite rolls, templates, boss spawning and transitions. `GameFlow` owns encounter state, upgrade gating, exits, boss and elite XP rewards, persistent reward forwarding and Rift Siphon kill healing. `BossBrain` owns phased combat and telegraphs; `BossVisualBuilder` and `BossHudController` own its appearance and encounter HUD. `HeroProgression` owns per-class run XP, levels, drafts and modifiers, with one `GrantUpgrade` path shared by normal choices and QA. `HeroMetaProgression` owns persistent profiles, rank thresholds, unlock summaries, immediate atomic JSON saves and corrupt-file recovery. `WarriorController` is the shared three-class hero controller retained under its original name for scene serialization; it combines persistent and run modifiers into live stats and routes E input to `HeroSecondaryAbility`. `ShieldChargeAbility`, `ArrowRainAbility`, `ChainLightningAbility`, `GuardPulseAbility`, `PowerShotAbility` and `RiftStormAbility` own concrete secondary casts, while the shared base owns cooldown, cancellation and area damage. `ArenaTemplateBuilder` owns deterministic Citadel/Crossroads/Ring Court architecture and its solid colliders. `Health` supports maximum-HP bonuses without unwanted full healing. `HeroAppearance` selects rigs; `CombatProjectile` handles ranged damage; `EnemyUnit` identifies every hostile, assigns the combat/camera separation layer and owns idempotent elite promotion and visuals; `OrcBrain` and `DemonBrain` implement normal and elite AI attacks. `HeroAbilityEffect` is also reused for enemy ground slams. `TargetLockController` refreshes after generation. `ThirdPersonCameraRig` handles lock-on framing and exposes camera telemetry. `VoxelActorAnimator` handles class and enemy motion. Scene construction and visuals remain in editor helpers.

`ShieldSupportBrain` and `FlankerBrain` own the two squad roles and their telegraphs. `Health` owns timed shield absorption before HP. `EnemySpecialCoordinator` is room-local, serializes special actions and releases them on completion, cancellation or death. `ShieldSupportVisual` and `FlankerVisual` provide the cyan projector and coral blade/scarf silhouettes.

`DimensionBackdrop` owns distant dimension scenery. `ArenaHazardSystem` owns room-local warning/pulse/recovery cycles and per-pulse hit sets. `DestructibleArenaSystem` seeds caches and rewards, while `DestructibleProp` marks valid non-enemy combat targets. Hero melee, projectiles and ability queries share the `EnemyUnit || DestructibleProp` target filter without granting enemy XP for props.

The QA runner is inert unless launched with QA arguments. Accelerated `riftclear`, `riftenter`, deterministic `riftelite [filter]`, `riftsquad`, `riftprop isolated`, `riftgrant [HeroUpgradeId]`, `riftmetagrant N`, `riftmetareset` and `bossdamage N` support progression, elite, modifier, squad, destructible-target, boss-phase and persistent-save tests and are not normal player controls. `riftprop isolated` disables enemies without damage or rewards, refreshes target lock and positions the hero; subsequent attacks still use real Input System input. `-bossStart` starts directly in the final room only for QA; `QA/boss-route.steps` verifies the normal route without it.

## Content list and sources

- Heroes, weapons, orcs, demons, elite crowns/rings, ruins, portal and biome props: original procedural voxel geometry and materials.
- Sky and lighting: URP procedural sky, directional/point lights and dimension-specific palettes.
- Architecture and arena surfaces: ambientCG Rock064 and Ground111 (CC0), with original neutral colour derivatives, normal and occlusion maps; full provenance in `CREDITS.md` and each asset folder's `SOURCE.txt`.
- Portal surface: original `CubeRift/PortalRift` shader.
- UI: original uGUI layout using dark translucent plates, cyan health, amber primary action and coral danger. Twenty-seven original class-specific upgrade icons are generated by `SourceAssets/UI/generate_upgrade_icons.py`.
- Audio: twenty-seven original synthesized WAV clips from `SourceAssets/Audio/generate_audio.py`, `generate_boss_audio.py` and `generate_secondary_abilities.py`; independent music and ambient loops for Overworld, Nether and End, a boss loop and combat/UI cues. Import and playback are verified through Unity and telemetry; human listening is not claimed.

## Focused checks for the 0.15.0 demo

Use a disposable `-qaOut` profile and a muted listener. `QA/settings_test.py` opens two independent players on that profile and checks key conflicts, cancellation, reload, camera movement, reset and pause. `QA/chest_test.py` verifies the amount and balance on screen, then resumes from a second process. `QA/class_balance_test.py` compares a standard and an unstable room with each class. Only the entry room is skipped for this comparison. The settings and chest checks also ran from an extracted Apple Silicon archive assembled by `QA/package_macos.py`.

## Required screens and checks

- Title with visible selected hero, class buttons/descriptions, persistent rank/XP/unlocks, Start, Quit and readable controls.
- Player HUD with class, persistent rank, run level, health, XP bar, dodge cooldown, dimension, location, room count, enemies and objective.
- Three-card upgrade draft with class identity, pending choice count and keyboard/click selection.
- Results with run statistics, persistent rank and earned meta XP, Retry and Menu without overlap.
- Enemy name and health above the model only while targeted; elite name, crown and rune ring remain readable.
- Boss HUD with name, phase, health bar and numeric HP; hidden after death and outside the encounter.
- Pause with Resume, Restart, Settings and Menu. Returning from Settings restores the pause screen without advancing simulation.
- Real-input checks for sword, arrow, area magic, enemy fireballs, heavy melee, death and focus cycling.
- Elite checks for every empowered attack, real damage, automatic generation, double XP and non-stacking repeat promotion.
- Full-location checks for every class and both new dimensions, including upgrades and portal entry.
- Live-stat and real-damage checks for class specials, shared upgrades, run modifiers, ability masteries and permanent/run stacking.
- Real-reward save, separate-process reload, all-class rank perks and corrupt-JSON recovery checks without touching the real player profile.
- HUD checks at 1280×720 and 1600×900, plus visual review of title, results, upgrade, combat and portal frames.

## Acceptance

The project compiles without errors and the macOS build starts on the title screen. All three classes can fight, take damage, earn XP, choose upgrades, clear a full location and cross the portal. The Rift Warden spawns naturally in the final room, executes three phased patterns, takes real class damage, damages the player, awards its reward once and opens the portal only after pending upgrades. Each RMB and E ability deals real damage and respects its independent cooldown. Upgrade effects apply to real stats and damage, stack correctly and gate exits until selected. Persistent enemy/room rewards produce class-specific ranks, survive application restart, affect real combat and combine with run modifiers. Saves are atomic, invalid JSON recovers through a backup and QA profiles remain isolated. Both demon archetypes navigate and damage the player. Every elite variant uses its empowered attack and awards double XP; generation works before enemy activation. Target cycling works across enemy types. New QA runs complete without logged errors or HUD-audit problems.

The prototype includes a branching route map, drops and room checkpoints. Mid-combat state is not persisted. Two pre-run secondary variants per class, three arena templates, five run-based boss relics and three route choices are implemented. Boss, dimension and secondary-ability audio are implemented and telemetry-verified, but human listening is not claimed.
