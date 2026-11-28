# CubeRift — prototype design

## Playable target

A third-person voxel action-roguelike prototype. The player controls a warrior, fights autonomous orcs and clears a sequence of 4–8 arenas per location. Ordinary rooms open a gate; the final room opens a portal to another dimension. The current sprint expands the original repeatable arena into a multi-room endless run with stronger visual identity and scaling encounters.

## Reference target

References are stored outside `Assets/` and are not shipped.

- `Reference/Target/portal-knights-01.jpg`: daylight voxel adventure, chunky silhouettes, cool stone ruins, teal-green foliage, warm flowers and props.
- `Reference/Target/trove-03.jpg`: saturated biome colours, block-built terrain, oversized weapons and bright combat effects.
- `Reference/Target/risk-of-rain-2-01.jpg`: third-person camera, central combat focus, enemy scale and clear attacks.
- `Reference/UI/_sheet.jpg`: settings screens used only for menu organisation and visible gameplay backdrop, not for HUD layout.

### Visual direction

The Overworld uses mossy green blockwork, amber inlays, cool stone and cyan crystals. Nether uses red rock, dark basalt and hot orange accents. End uses violet stone, pale tiles and cold crystals. Modular bevelled cubes retain the voxel style while catching highlights. The warrior uses indigo/steel armour, amber trim, a plume and cape; orcs use moss green skin, dark plate, leather and rust-red weapons. The portal combines stone/metal rings, cyan-violet runes, particles and a spiral rift. Bloom and colour grading support emissive details without replacing readable silhouettes.

## Pillars

1. Responsive movement and camera-relative melee combat.
2. Readable enemy intent: approach, wind-up, strike, recovery.
3. A multi-room run with meaningful location milestones, not a portal after every fight.
4. Gradual difficulty scaling and reproducible seeds.
5. Data structure ready for three classes, progression and larger room graphs.

## Controls and feel targets

- WASD: camera-relative movement.
- Mouse: orbit camera with inverted vertical input.
- Left mouse: sword attack.
- Space: dodge with a short cooldown.
- Q: cycle living enemies within 18 m; clear after the last unselected target.
- Middle mouse: toggle the nearest target.
- Esc: pause/resume.
- Enter: focused menu action.
- R: restart from results.

Target locomotion: 5.5 m/s, acceleration 35 m/s², rotation 720°/s, dodge about 4 m over 0.25 s. Player attack: 0.42 s total, active hit at 0.16 s, range 2.4 m. Orc windup scales downward from 0.85 s but remains telegraphed; attack recovery remains readable.

## Current run loop

1. `RiftRunController` derives a room seed from the run seed, depth and location.
2. Location 1 contains 4 rooms. Each new location adds one room up to the cap of 8.
3. Each arena uses a 27×27 foundation, a seeded column layout, rune pattern and biome details. Overworld, Nether and End have separate palettes and props.
4. Early encounters contain 2–3 orcs; later encounters contain up to 6. Health, damage and speed scale, windup becomes shorter, and Orc Brutes appear from depth 3 in eligible rooms.
5. Clearing an ordinary room activates a rising gate. Only the final room contains a portal. Movement remains available in `RiftOpen`.
6. Gate entry advances to the next room and heals 15 HP. Portal entry advances to room 1 of the next location, heals 30 HP and selects a different dimension.
7. Transitions clear old actors, rebuild the arena and NavMesh, preserve the warrior, clear target lock and reset the camera without a scene reload.

A `-runSeed N` command-line argument supports repeatable QA runs. Dimension selection intentionally does not repeat the immediately previous dimension.

## Architecture

Unity 6000.0.72f1, Universal Render Pipeline, Input System, Cinemachine, AI Navigation, uGUI/TextMeshPro. Assembly definitions separate runtime, editor and QA code.

`RiftRunController` owns room/location identity, seeded assembly, difficulty, templates and transitions. `GameFlow` owns encounter state and gate/portal activation. `RoomExitController` and `PortalController` own their respective exit behaviour. `VoxelGeometry` supplies bevelled modular meshes; `VoxelActorAnimator` handles articulated motion; `AmbientVoxel` animates environmental details. `TargetLockController` refreshes after generation. Scene construction and rendering upgrades remain in editor code; `AgentScripts/BuildPrototype.cs` mirrors `Assets/Editor/BuildPrototype.cs`.

The QA runner is inert unless launched with QA arguments. Its accelerated `riftclear` and `riftenter` commands support long progression tests and are not normal player controls.

## Content list and sources

- Warrior, weapons, orcs, ruins, portal and biome props: original procedural voxel geometry and materials; no external actor is claimed.
- Sky and lighting: URP procedural sky, directional/point lights and dimension-specific palettes.
- Portal surface: original `CubeRift/PortalRift` shader.
- UI: original uGUI layout using dark translucent plates, cyan health, amber primary action and coral danger.
- Audio: not yet implemented; only original or properly licensed cues may be added.

## Required screens and checks

- Title with gameplay world backdrop, Start, Quit and readable controls.
- Player HUD with health, dodge cooldown, dimension, location, room count, enemy count and current objective.
- Enemy health above the model only while targeted.
- Pause with Resume, Restart and Menu; defeat results with Retry and Menu.
- Real-input combat checks for damage, dodge, death, focus cycling and menus.
- Full location checks: ordinary rooms activate only gates, final rooms activate only portals, physical portal entry changes dimension and room count grows to 8.
- Long progression checks for generation, NavMesh, scaling and runtime errors.
- Visual checks for all dimensions, actor details, gates, closed/opening/fully open portal, camera clearance and HUD layout.
- Windows executable launched directly or through a `.cmd` launcher.

## Acceptance

The project compiles without errors and the Windows build starts on the title screen. The warrior can fight multiple orcs, lock and cycle targets, take damage, dodge, die and retry. A complete location contains 4–8 rooms, only its final room opens a portal, and the next location increases the room count up to 8. The long progression test and real-input combat checks pass without logged errors or HUD-audit problems.

This remains a prototype: no claim is made about archer/mage classes, experience choices, persistent class progression, loot, bosses, audio or a branching dungeon graph until those systems are implemented.
