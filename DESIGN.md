# CubeRift — prototype design

## Playable target

A third-person voxel action-roguelike prototype. The player selects Warrior, Archer or Mage, fights autonomous enemy squads and clears 4–8 arenas per location. Ordinary rooms open a gate; the final room opens a portal to another dimension. This sprint adds persistent per-class ranks, permanent bonuses and isolated atomic save recovery on top of the existing run builds, active abilities and elite enemies.

## Reference target

References are stored outside `Assets/` and are not shipped.

- `Reference/Target/portal-knights-01.jpg`: daylight voxel adventure, chunky silhouettes, cool stone ruins, teal-green foliage and warm props.
- `Reference/Target/trove-03.jpg`: saturated biome colours, block-built terrain, oversized weapons and bright combat effects.
- `Reference/Target/risk-of-rain-2-01.jpg`: third-person camera, central combat focus, enemy scale and readable attacks.
- `Reference/UI/_sheet.jpg`: menu organisation and visible gameplay backdrop, not a HUD layout to copy.

### Visual direction

Overworld uses mossy green blockwork, amber inlays, cool stone and cyan crystals. Nether uses red rock, dark basalt and hot orange accents. End uses violet stone, pale tiles and cold crystals. Modular bevelled cubes retain the voxel style while catching highlights.

Warrior uses indigo/steel armour, amber trim, a plume, cape and sword. Archer uses a green hood, leather armour, bow and quiver. Mage uses a violet robe, hood and crystal staff. Orcs use green skin, dark plate and rust-red weapons. Demon Caster uses violet skin, wings and a magical staff; Demon Brute uses red skin, heavy armour, horns and an oversized cleaver. The portal combines stone/metal rings, cyan-violet runes, particles and a spiral rift.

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
- Ability cooldowns are independent of basic attack recovery and dodge. Damage upgrades modify ability damage; attack-speed upgrades do not shorten active cooldowns. `Rift Alacrity`, persistent rank perks and mastery reductions do affect them, with a final 2 s minimum.
- HUD shows the class ability name, remaining cooldown and a separate fill bar.

## Run progression

- Enemy rewards: Orc Guard 30 XP, Orc Brute 45 XP, Demon Caster 35 XP, Demon Brute 50 XP. Elites award twice the archetype reward.
- Room-clear reward: `20 + 5 × (depth - 1)` XP. Experience beyond a threshold carries forward.
- Level 2 costs 60 XP; later thresholds grow by about 30%, rounded to a multiple of 5.
- Each level grants one choice from three cards after clearing the current room. The first card is always the class special; the other two are sampled from shared upgrades without replacement within that draft.
- Shared upgrades: +18% damage, +15 maximum HP plus 15 healing, +8% movement speed with shorter dodge cooldown, and 10% faster attack recovery. Additional cards provide `Rift Fury` (+12% basic and ability damage), `Rift Alacrity` (0.88× ability cooldown, 0.5 multiplier floor) and `Rift Siphon` (3 HP per kill).
- Upgrades stack. Cooldown reduction is clamped to preserve playable attack, dodge and ability timing.
- The upgrade state pauses gameplay. The gate or portal stays closed until every pending choice for that draft is resolved by click or keys 1/2/3.
- Class run states are independent and reset for a new run. Permanent rank modifiers are applied separately.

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
- All elites receive 1.6× HP, 1.25× damage, 1.1× speed and 0.9× windup. Promotion is idempotent and safe before `Awake` or on a live enemy. Gold crown, rune ring, larger rig and `ELITE` prefix communicate the variant; XP is doubled.
- Elite chance begins at depth 2 and is `min(35%, 4% + depth × 2.5%)`. Final rooms from depth 3 guarantee an elite first enemy.

Overworld is primarily orcs with occasional casters in deeper rooms. Nether mixes both demon types and orc brutes. End emphasizes casters and demon brutes. Difficulty modifies health, damage, speed and windup without removing attack readability.

## Controls and feel targets

- WASD: camera-relative movement.
- Mouse: orbit camera with inverted vertical input.
- Left mouse: class basic attack.
- Right mouse: class active ability with an independent cooldown.
- Space: dodge with a short cooldown.
- Q: cycle living enemies within 18 m; clear after the last unselected target.
- Middle mouse: toggle the nearest target.
- Esc: pause/resume.
- Enter: focused menu action.
- R: restart from results.
- 1/2/3 on title: select Warrior/Archer/Mage.
- 1/2/3 on upgrade screen: select the corresponding card.

## Current run loop

1. `RiftRunController` derives a room seed from the run seed, depth and location.
2. Location 1 contains 4 rooms. Each new location adds one room up to the cap of 8.
3. Each arena uses a 27×27 foundation, seeded column layout, rune pattern and biome details.
4. Early encounters contain 2–3 enemies; later encounters contain up to 6. Archetype composition depends on the dimension.
5. Enemy deaths and room completion award run XP and immediately saved persistent meta XP. Level-ups queue upgrade choices.
6. If a level was gained, clearing the room opens the upgrade draft. Selection applies modifiers immediately and only then opens the exit.
7. Clearing an ordinary room activates a rising gate. Only the final room contains a portal.
8. Gate entry advances to the next room and heals 15 HP. Portal entry advances to room 1 of the next location, heals 30 HP and selects a different dimension.
9. Transitions clear old actors, rebuild the arena and NavMesh, then activate and configure the new encounter. The selected hero, run depth, health, class level, XP and upgrades are preserved; persistent rank stats remain applied; target lock and camera reset.

A `-runSeed N` command-line argument supports repeatable QA runs. Dimension selection intentionally does not repeat the immediately previous dimension.

## Architecture

Unity 6000.0.72f1, Universal Render Pipeline, Input System, Cinemachine, AI Navigation, uGUI/TextMeshPro. Assembly definitions separate runtime, editor and QA code.

`RiftRunController` owns room identity, seeded assembly, difficulty, elite rolls, templates and transitions. `GameFlow` owns encounter state, upgrade gating, exits, elite XP rewards, persistent reward forwarding and Rift Siphon kill healing. `HeroProgression` owns per-class run XP, levels, drafts and modifiers, with one `GrantUpgrade` path shared by normal choices and QA. `HeroMetaProgression` owns persistent profiles, rank thresholds, unlock summaries, immediate atomic JSON saves and corrupt-file recovery. `WarriorController` is the shared three-class hero controller retained under its original name for scene serialization; it combines persistent and run modifiers into live stats. `Health` supports maximum-HP bonuses without unwanted full healing. `HeroAppearance` selects rigs; `CombatProjectile` handles ranged damage; `EnemyUnit` identifies every hostile and owns idempotent elite promotion and visuals; `OrcBrain` and `DemonBrain` implement normal and elite AI attacks. `HeroAbilityEffect` is also reused for enemy ground slams. `TargetLockController` refreshes after generation. `VoxelActorAnimator` handles class and enemy motion. Scene construction and visuals remain in editor helpers.

The QA runner is inert unless launched with QA arguments. Accelerated `riftclear`, `riftenter`, deterministic `riftelite [filter]`, `riftgrant [HeroUpgradeId]`, `riftmetagrant N` and `riftmetareset` support progression, elite, modifier and persistent-save tests and are not normal player controls.

## Content list and sources

- Heroes, weapons, orcs, demons, elite crowns/rings, ruins, portal and biome props: original procedural voxel geometry and materials.
- Sky and lighting: URP procedural sky, directional/point lights and dimension-specific palettes.
- Portal surface: original `CubeRift/PortalRift` shader.
- UI: original uGUI layout using dark translucent plates, cyan health, amber primary action and coral danger.
- Audio: not yet implemented; only original or properly licensed cues may be added.

## Required screens and checks

- Title with visible selected hero, class buttons/descriptions, persistent rank/XP/unlocks, Start, Quit and readable controls.
- Player HUD with class, persistent rank, run level, health, XP bar, dodge cooldown, dimension, location, room count, enemies and objective.
- Three-card upgrade draft with class identity, pending choice count and keyboard/click selection.
- Results with run statistics, persistent rank and earned meta XP, Retry and Menu without overlap.
- Enemy name and health above the model only while targeted; elite name, crown and rune ring remain readable.
- Pause with Resume, Restart and Menu.
- Real-input checks for sword, arrow, area magic, enemy fireballs, heavy melee, death and focus cycling.
- Elite checks for every empowered attack, real damage, automatic generation, double XP and non-stacking repeat promotion.
- Full-location checks for every class and both new dimensions, including upgrades and portal entry.
- Live-stat and real-damage checks for class specials, shared upgrades, run modifiers, ability masteries and permanent/run stacking.
- Real-reward save, separate-process reload, all-class rank perks and corrupt-JSON recovery checks without touching the real player profile.
- HUD checks at 1280×720 and 1600×900, plus visual review of title, results, upgrade, combat and portal frames.

## Acceptance

The project compiles without errors and the Windows build starts on the title screen. All three classes can fight, take damage, earn XP, choose upgrades, clear a full location and cross the portal. Each RMB ability deals real damage and respects its independent cooldown. Upgrade effects apply to real stats and damage, stack correctly and gate exits until selected. Persistent enemy/room rewards produce class-specific ranks, survive application restart, affect real combat and combine with run modifiers. Saves are atomic, invalid JSON recovers through a backup and QA profiles remain isolated. Both demon archetypes navigate and damage the player. Every elite variant uses its empowered attack and awards double XP; generation works before enemy activation. Target cycling works across enemy types. New QA runs complete without logged errors or HUD-audit problems.

This remains a prototype: no claim is made about loot, additional ability slots, bosses, audio or a branching dungeon graph until those systems are implemented.
