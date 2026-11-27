# Progress

## Done

- Unity `6000.0.72f1`, active Personal licence, URP, Input System, Cinemachine `3.1.8`, AI Navigation `2.0.12`, uGUI/TextMeshPro.
- Gameplay and UI references collected and inspected; sprint target and acceptance checks recorded in `DESIGN.md`.
- Runtime systems: `GameFlow`, `Health`, `WarriorController`, `ThirdPersonCameraRig`, `TargetLockController`, `EnemyTargetDisplay`, `OrcBrain`, `PortalController`, `VoxelActorAnimator`, `HudController`, `RiftRunController`.
- Repeatable editor scene generator in `AgentScripts/BuildPrototype.cs`, synchronized with `Assets/Editor/BuildPrototype.cs`.
- Main scene, voxel warrior, articulated orcs, portal, title, HUD, pause and results.
- Seeded room generation with reproducible `runSeed`, three dimension themes (`Overworld`, `Nether`, `End`), three column layouts, runes and themed surroundings.
- Complete room loop: kill every enemy → activate the portal → physically enter it → rebuild the room and NavMesh without reloading the scene.
- Two enemies in the first rooms, gradually increasing to four in later rooms. Portal transitions preserve the warrior, heal up to 25 HP, clear target lock and reset the camera.
- Fixed filled health-bar sprites: HP values and visible fill change together.
- Target lock with Q cycling, middle-mouse toggle, automatic focus camera and target-aware attack facing. Verified cycling between two simultaneous orcs and clearing focus.
- Enemy name, numeric HP and health bar above the selected orc only; top enemy HUD removed.
- Title controls use hyphens and include target controls.
- Inverted vertical camera input; centered target health bar inside its frame; 240 FPS cap with vSync disabled.
- Dead orcs disable their animator so their bodies remain fallen.
- Windows release executable and launcher.
- Recovered Unity's generated asset cache and malformed new-script metadata after the system restart; source files were preserved and fresh metadata was generated.

## Verified

- Compilation: 0 errors.
- Final Windows build: succeeded, 0 errors and 0 build warnings; executable about 97 MB.
- `QA/rift-loop-two`, run seed `2`: `Overworld 01 → End 02 → Overworld 03`. Both transitions were triggered by real movement into the active portal. Each new room contained two live orcs and a valid NavMesh. Q cycle: `Orc_2 → Orc → None`. Player HP after the second transition: 50. `target_fps=240`, `vsync=0`, no logged QA errors, HUD audit found 0 problems.
- `QA/rift-nether`, run seed `1`: entered depth 2 in Nether with two enemies and room seed `15839`; no logged QA errors and HUD audit found 0 problems.
- Visual review of the final rift-loop captures: Overworld, Nether and End themes are distinct, the rear wall does not obscure the player, the portal reads as active, and dead orcs lie on the ground.
- `QA/inverted-camera-240`: upward mouse movement changes camera pitch 20.00 → 13.60 and downward movement restores 20.00; target health remains centered; HUD audit reports 0 problems.
- `QA/focus-health-round1`: target selection/clearing, middle-mouse toggle, player HP 100 → 80 → 60 and orc HP 100 → 75 → 50 → 25 → 0 verified. Victory and target clearing on death work.
- `QA/final-playtest`: earlier build completed start → movement → pause → resume → dodge → victory → retry.
- `QA/defeat-menu-isolated`: player died without attacking and Results Menu returned to title.
- `QA/dodge-check`: timed dodge crossed the first strike at 100 HP; the next ordinary strike reduced HP to 80.

## Known limitations

- Rooms are single seeded combat arenas, not a connected procedural dungeon graph.
- Only the warrior and orc are available. There is no experience, upgrade choice, class progression, loot or persistent meta-progression yet.
- Dimension selection and layouts are procedural but deliberately compact; no biome-specific enemy sets or bosses yet.
- Greybox primitives and flat colours are deliberate for this stage; no final asset pack or audio.
- Two unused template packages remain (`collab-proxy`, `multiplayer.center`); they do not block the build.
- Orc windup/recovery intentionally appears stationary in telemetry; this is not a navigation stall.

## Next

1. Experience rewards and a choice of upgrades after clearing a room.
2. Warrior progression and unlocks, then a shared class-progression model.
3. Archer and mage controllers with separate progression.
4. More enemy archetypes, biome-specific encounters and connected room graphs.
