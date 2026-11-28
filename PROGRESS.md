# Progress

## Done

- Unity `6000.0.72f1`, active Personal licence, URP, Input System, Cinemachine `3.1.8`, AI Navigation `2.0.12`, uGUI/TextMeshPro.
- Runtime systems: `GameFlow`, `Health`, `WarriorController`, `ThirdPersonCameraRig`, `TargetLockController`, `EnemyTargetDisplay`, `OrcBrain`, `PortalController`, `RoomExitController`, `VoxelActorAnimator`, `VoxelGeometry`, `AmbientVoxel`, `HudController`, `RiftRunController`.
- Repeatable editor scene generator in `AgentScripts/BuildPrototype.cs`, synchronized with `Assets/Editor/BuildPrototype.cs`; visual upgrades are isolated in `PrototypeVisualUpgrade`.
- Multi-room endless structure: locations contain 4, 5, 6, 7 and then at most 8 rooms. Ordinary rooms open a rising gate; only the final room builds a dimension portal.
- Encounter scaling: up to 6 enemies, increased health/damage/speed, shorter attack windup and stronger Orc Brute variants.
- Room transitions heal 15 HP and dimension transitions heal 30 HP; the warrior, run depth and target/camera reset behaviour are preserved correctly.
- Expanded 27×27 arenas with seeded column layouts, tiles, rune circles, broken walls, rubble, torches, floating islands and biome-specific plants, basalt/lava or End crystals.
- Detailed articulated voxel warrior and orcs, bevelled geometry, staged attack/windup/hit/dodge animation and weapon trails.
- Multi-layer portal with independent rings, orbit runes, animated spiral surface, activation burst, ambient particles and entry gating until the opening has progressed.
- URP rendering polish: Bloom, Neutral Tonemapping, Color Adjustments, Vignette, 4× MSAA and 65 m shadow distance.
- Target lock with Q cycling, middle-mouse toggle, automatic focus camera and target-aware attack facing. Enemy name, numeric HP and health bar appear above the selected orc only.
- HUD identifies dimension, location, room count, enemies and the correct gate/portal objective. Title and objective text use dark backing plates.
- Inverted vertical camera input, 240 FPS cap with vSync disabled, and pull-forward camera deocclusion.
- Windows release executable and launcher.
- QA-only accelerated room clearing and transition commands in the inert-unless-invoked `QaPlaytest` runner, used to test long progression chains without changing normal game balance.

## Verified

- Final Windows build: succeeded, 0 errors and 0 build warnings; executable about 97 MB before compression.
- `QA/upgrade-soak`, run seed `240511`: 38 rooms completed, depth 1–39. Room counts progressed through 4, 5, 6, 7, 8 and 8; six dimension portals opened and transitioned correctly. All ordinary exits were gates and all final exits were portals. No logged QA errors. Average measured rate: about 226 FPS.
- `QA/upgrade-chain`: first location progressed `1/4 → 2/4 → 3/4 → 4/4`; real movement into the active portal entered location 2, room 1/5, in a different dimension.
- Real-input combat: player HP 100 → 80 after an orc hit and orc HP 100 → 75 after a sword hit; dodge, target HP display and world-space layout checked.
- Q cycle verified as `Orc → Orc_2 → None → Orc`; no stale target between rooms.
- HUD audit at 1280×720 and 1600×900: 0 overflow, offscreen or overlap problems.
- Visual review: detailed warrior/orcs, enlarged arenas, distinct Overworld/Nether/End palettes, rising gates, closed/opening/fully open portal and unobstructed final camera.
- Earlier checks remain relevant for movement, pause, restart, defeat, return to menu, dodge invulnerability, damage, focus and inverted camera.

## Known limitations

- Rooms are seeded combat arenas linked sequentially, not a branching procedural dungeon graph.
- Only the warrior and orc family are available. There is no experience, upgrade choice, class progression, loot or persistent meta-progression yet.
- Biome-specific enemy sets, bosses, audio and final external asset packs are not implemented.
- The 240 FPS setting is a cap, not a hardware-independent performance guarantee.
- Two unused template packages remain (`collab-proxy`, `multiplayer.center`); they do not block the build.
- Orc windup/recovery intentionally appears stationary in telemetry; this is not a navigation stall.

## Next

1. Experience rewards and a choice of upgrades after clearing a room.
2. Warrior progression and unlocks, then a shared class-progression model.
3. Archer and mage controllers with separate progression.
4. More enemy archetypes, biome-specific encounters, bosses and connected room graphs.
