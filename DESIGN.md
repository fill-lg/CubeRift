# CubeRift — prototype design

## Playable target

A third-person voxel action-roguelike prototype. The player selects Warrior, Archer or Mage, fights autonomous enemy squads and clears 4–8 arenas per location. Ordinary rooms open a gate; the final room opens a portal to another dimension. This sprint adds three genuinely different combat styles, class visuals and biome-specific enemy archetypes.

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
4. Gradual difficulty scaling and reproducible encounter seeds.
5. Shared combat/targeting interfaces that support additional classes and enemy archetypes.

## Class targets

| Class | HP | Speed | Damage | Attack |
| --- | ---: | ---: | ---: | --- |
| Warrior | 120 | 5.5 m/s | 25 | 0.42 s melee cycle, active hit at 0.16 s |
| Archer | 90 | 5.9 m/s | 18 | 27 m/s arrow, 22 m range, 0.44 s cycle |
| Mage | 85 | 5.2 m/s | 34 | 17 m/s bolt, 18 m range, 2.15 m splash, 0.72 s cycle |

All classes share camera-relative movement, acceleration 35 m/s², rotation 720°/s and a 0.25 s dodge with cooldown. Selection is made on the title screen by buttons or keys 1/2/3 and is retained across scene restarts within the application session.

## Enemy targets

- Orc Guard: baseline pursuit and telegraphed melee attack.
- Orc Brute: more health and damage, slightly slower heavy variant.
- Demon Caster: projectile attack, prefers range, retreats when pressured and ignores allied bodies but not walls for line of sight.
- Demon Brute: high health and damage, slow pursuit, long windup and close-range strike.

Overworld is primarily orcs with occasional casters in deeper rooms. Nether mixes both demon types and orc brutes. End emphasizes casters and demon brutes. Difficulty modifies health, damage, speed and windup without removing attack readability.

## Controls and feel targets

- WASD: camera-relative movement.
- Mouse: orbit camera with inverted vertical input.
- Left mouse: class attack.
- Space: dodge with a short cooldown.
- Q: cycle living enemies within 18 m; clear after the last unselected target.
- Middle mouse: toggle the nearest target.
- Esc: pause/resume.
- Enter: focused menu action.
- R: restart from results.
- 1/2/3 on title: select Warrior/Archer/Mage.

## Current run loop

1. `RiftRunController` derives a room seed from the run seed, depth and location.
2. Location 1 contains 4 rooms. Each new location adds one room up to the cap of 8.
3. Each arena uses a 27×27 foundation, seeded column layout, rune pattern and biome details.
4. Early encounters contain 2–3 enemies; later encounters contain up to 6. Archetype composition depends on the dimension.
5. Clearing an ordinary room activates a rising gate. Only the final room contains a portal.
6. Gate entry advances to the next room and heals 15 HP. Portal entry advances to room 1 of the next location, heals 30 HP and selects a different dimension.
7. Transitions clear old actors, rebuild the arena and NavMesh, then activate and configure the new encounter. The selected hero, run depth and health are preserved; target lock and camera reset.

A `-runSeed N` command-line argument supports repeatable QA runs. Dimension selection intentionally does not repeat the immediately previous dimension.

## Architecture

Unity 6000.0.72f1, Universal Render Pipeline, Input System, Cinemachine, AI Navigation, uGUI/TextMeshPro. Assembly definitions separate runtime, editor and QA code.

`RiftRunController` owns room identity, seeded assembly, difficulty, templates and transitions. `GameFlow` owns encounter state and exits. `WarriorController` is the shared three-class hero controller retained under its original name for scene serialization. `HeroAppearance` selects rigs; `CombatProjectile` handles ranged damage; `EnemyUnit` identifies every hostile; `OrcBrain` and `DemonBrain` implement AI. `TargetLockController` refreshes after generation. `VoxelActorAnimator` handles class and enemy motion. Scene construction and visuals remain in editor helpers.

The QA runner is inert unless launched with QA arguments. Accelerated `riftclear` and `riftenter` support progression tests and are not normal player controls.

## Content list and sources

- Heroes, weapons, orcs, demons, ruins, portal and biome props: original procedural voxel geometry and materials.
- Sky and lighting: URP procedural sky, directional/point lights and dimension-specific palettes.
- Portal surface: original `CubeRift/PortalRift` shader.
- UI: original uGUI layout using dark translucent plates, cyan health, amber primary action and coral danger.
- Audio: not yet implemented; only original or properly licensed cues may be added.

## Required screens and checks

- Title with visible selected hero, class buttons/descriptions, Start, Quit and readable controls.
- Player HUD with class, health, dodge cooldown, dimension, location, room count, enemies and objective.
- Enemy name and health above the model only while targeted.
- Pause with Resume, Restart and Menu; defeat results with Retry and Menu.
- Real-input checks for sword, arrow, area magic, enemy fireballs, heavy melee, death and focus cycling.
- Full-location checks for every class and both new dimensions.
- HUD checks at 1280×720 and 1600×900, plus visual review of class and demon models.

## Acceptance

The project compiles without errors and the Windows build starts on the title screen. All three classes can fight, take damage, clear a full location and cross the portal. Both demon archetypes navigate and damage the player. Target cycling works across enemy types. New QA runs complete without logged errors or HUD-audit problems.

This remains a prototype: no claim is made about experience choices, persistent class progression, loot, bosses, audio or a branching dungeon graph until those systems are implemented.
