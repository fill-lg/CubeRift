# CubeRift — prototype design

## Playable target

A third-person voxel action-roguelike prototype. The player controls a warrior, fights autonomous orcs, opens a portal by clearing the room and enters a newly generated arena in one of three dimensions. The current sprint expands the original single combat encounter into a repeatable endless-room loop.

## Reference target

References are stored outside `Assets/` and are not shipped.

- `Reference/Target/portal-knights-01.jpg`: daylight voxel adventure, chunky silhouettes, cool stone ruins, teal-green foliage, warm flowers and props. Useful for palette, block scale and a readable player silhouette.
- `Reference/Target/trove-03.jpg`: saturated biome colours, block-built terrain, oversized weapons and bright combat effects. Useful for voxel actors and the portal landmark.
- `Reference/Target/risk-of-rain-2-01.jpg`: third-person camera, central combat focus, enemy scale and clear attacks. Useful for camera distance, encounter readability and hit feedback.
- `Reference/UI/_sheet.jpg`: settings screens from Portal Knights and Risk of Rain 2. Useful only for menu organisation and visible gameplay backdrop, not for HUD layout.

### Visual direction

Daylight in the Overworld, no rain or fog hiding the scene. A compact floating-island ruin: mossy green blockwork with amber inlaid tiles, broken cool-stone walls, columns and crystalline plants. The warrior uses indigo/steel with an amber sword; orcs use moss green, dark leather and rust-red weapons. Attacks use amber for the player and coral red for enemies. The inactive portal is desaturated violet; the active portal is bright cyan/violet.

Nether shifts the same modular room language towards red rock and hot orange accents. End uses dark violet stone, pale crystals and a colder void-like environment. These are procedural greybox biome themes, not final Minecraft-inspired asset sets.

## Pillars

1. Responsive movement and camera-relative melee combat.
2. Readable enemy intent: approach, wind-up, strike, recovery.
3. A repeatable room loop rather than disconnected systems.
4. Reproducible seeds and data structure ready for three classes, progression and larger room graphs.

## Controls and feel targets

- WASD: camera-relative movement.
- Mouse: orbit camera with inverted vertical input.
- Left mouse: sword attack; three-hit timing is not in this sprint.
- Space: dodge with a short cooldown.
- Q: cycle living enemies within 18 m; clear after the last unselected target.
- Middle mouse: toggle the nearest target. While locked, the camera keeps the target in front of the player.
- Esc: pause/resume.
- Enter: focused menu action.
- R: restart from results.

Target locomotion: 5.5 m/s, acceleration 35 m/s², rotation 720°/s, dodge about 4 m over 0.25 s. Player attack: 0.42 s total, active hit at 0.16 s, range 2.4 m. Orc attack: 0.85 s wind-up, readable coral indicator, 1.0 s recovery.

## Current room loop

1. `RiftRunController` derives a room seed from the run seed and depth.
2. The seed selects Overworld, Nether or End, a column layout, runes and surroundings.
3. Two orcs spawn in the early rooms; the count gradually increases to four with depth.
4. `GameFlow` stays in `Playing` until every enemy is dead, then enters `RiftOpen` and activates the portal. Movement remains available.
5. Physical entry within portal range starts `Transitioning`. The controller clears dead actors, rebuilds the arena and NavMesh, preserves the warrior, heals up to 25 HP, clears target lock and resets the camera.
6. The next room begins without a scene reload or a blocking Victory screen. Depth and dimension are shown in the HUD.

A `-runSeed N` command-line argument supports repeatable QA runs.

## Architecture

Unity 6000.0.72f1, Universal Render Pipeline, Input System, Cinemachine, AI Navigation, uGUI/TextMeshPro. Assembly definitions separate runtime and editor code.

Runtime systems: `GameFlow`, `Health`, `WarriorController`, `TargetLockController`, `EnemyTargetDisplay`, `ThirdPersonCameraRig`, `OrcBrain`, `PortalController`, `HudController`, `RiftRunController`, `VoxelActorAnimator`.

`RiftRunController` owns seeded room assembly, dimension materials, actor/portal templates, encounter population and transitions. `GameFlow` owns encounter state. `TargetLockController` refreshes its enemy list after room generation. Scene construction and build automation remain in editor code; `AgentScripts/BuildPrototype.cs` mirrors `Assets/Editor/BuildPrototype.cs`.

## Content list and sources

- Warrior, weapon, orcs: deliberate original voxel greybox built from articulated cubes. Search terms for replacement/iteration: `CC0 voxel warrior animated`, `Quaternius orc`, `Kenney blocky characters`. No external actor is claimed yet.
- Ruins, ground and dimension variants: original modular block geometry; flat-colour materials are the stated voxel art direction. Later search: `Kenney modular castle`, `CC0 voxel dungeon kit`.
- Sky and lighting: URP procedural sky, directional light and dimension-specific palettes.
- UI: original uGUI layout using dark translucent plates, cyan focus, amber primary action and coral danger. No copied screens.
- Audio: not yet implemented; only original or properly licensed cues may be added.

## Required screens and checks

- Title with gameplay world backdrop, Start and Quit.
- Player HUD with health, dodge cooldown, dimension, depth, enemy count and current objective.
- Enemy health above the model only while targeted.
- Pause with Resume, Restart and Menu; defeat results with Retry and Menu.
- Real-input combat checks for damage, dodge, death, focus cycling and menus.
- Rift-loop checks: clear all enemies → activate portal → walk into it → enter at least two subsequent seeded rooms with live enemies and valid NavMesh.
- Visual checks for all three dimensions, fallen enemies, camera clearance and HUD/world-space health layout.
- Build: Windows executable launched through a `.cmd` launcher.

## Acceptance

The project compiles without errors and the Windows build starts on the title screen. The warrior can fight multiple orcs, lock and cycle targets, take damage, dodge, die and retry. Clearing every enemy activates the portal; physically entering it produces another playable seeded room. The tested three-room chain and Nether transition pass without logged errors or HUD-audit problems.

This remains a prototype: no claim is made about archer/mage classes, experience choices, persistent class progression, loot, bosses or a connected dungeon graph until those systems are implemented.
