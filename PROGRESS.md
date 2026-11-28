# Progress

## Done

- Unity `6000.0.72f1`, active Personal licence, URP, Input System, Cinemachine `3.1.8`, AI Navigation `2.0.12`, uGUI/TextMeshPro.
- Three selectable heroes with persistent selection across in-app scene restarts: Warrior, Archer and Mage. Title buttons and keys 1/2/3 configure health, movement, attacks, model and animation.
- Warrior: 120 HP, 5.5 m/s, 25 melee damage. Archer: 90 HP, 5.9 m/s, 18 projectile damage and 22 m range. Mage: 85 HP, 5.2 m/s, 34 projectile damage, 18 m range and 2.15 m splash radius.
- `CombatProjectile` supports hero/enemy ownership, direct hits, area damage, arrows, arcane bolts and fireballs. Opponent filtering prevents friendly fire.
- `HeroAppearance` switches articulated warrior/archer/mage rigs. New class visuals include hoods, bow, quiver, robe, staff, crystal and class-specific materials.
- `EnemyUnit` provides a shared enemy marker, archetype and display name for targeting, combat, UI and QA.
- `DemonBrain` adds a ranged caster and heavy melee brute. Caster keeps distance, checks line of sight, telegraphs and fires; brute pursues and performs a slower heavy attack.
- Biome encounter composition: Overworld primarily Orc Guard/Brute, Nether mixed demons and orcs, End primarily Demon Caster/Brute. All archetypes scale with depth.
- Multi-room endless structure: locations contain 4, 5, 6, 7 and then at most 8 rooms. Ordinary rooms open a rising gate; only the final room builds a dimension portal.
- Encounter scaling: up to 6 enemies, increased health/damage/speed and shorter attack windup. Room transitions heal 15 HP and dimension transitions heal 30 HP.
- Expanded 27×27 arenas with seeded column layouts, tiles, rune circles, broken walls, rubble, torches, floating islands and biome-specific details.
- Detailed articulated voxel actors, bevelled geometry, staged class attacks, windup/hit/dodge animation and weapon trails.
- Multi-layer portal with independent rings, orbit runes, animated spiral surface, activation burst and entry gating.
- URP rendering polish: Bloom, Neutral Tonemapping, Color Adjustments, Vignette, 4× MSAA and 65 m shadow distance.
- Target lock works with every `EnemyUnit`: Q cycling, middle-mouse toggle, focus camera and target-aware attacks. Enemy name, numeric HP and health bar appear above the selected enemy only.
- Navigation is built before runtime enemies are activated. Inactive source templates no longer create agents before the first NavMesh exists.
- Inverted vertical camera input, 240 FPS cap with vSync disabled, and pull-forward camera deocclusion.
- Repeatable editor scene generator and isolated visual helpers: `BuildPrototype`, `PrototypeVisualUpgrade`, `PrototypeClassVisuals`.
- Windows release executable and launcher.
- QA-only accelerated room clearing and transition commands in the inert-unless-invoked `QaPlaytest` runner.

## Verified in v0.3.0

- Final Windows build: succeeded, 0 errors and 0 build warnings; executable about 97 MB before compression.
- Archer, Mage and Warrior each complete the first location through rooms 1/4, 2/4, 3/4 and 4/4, open the final portal and enter location 2, room 1/5.
- Warrior real-input melee: Orc HP 100 → 75 → 50 → 25; Orc attacks reduce player HP correctly.
- Archer real-input hits: Orc HP 100 → 82 → 64 → 46. Selection remains Archer after Pause → Menu → Start.
- Mage real-input hits: 34 damage to the main target and a nearby second Orc in the same blast; repeated hits correctly reduce HP and kill.
- Demon Caster fireball: Player HP reduced by 20. Demon Brute melee: Player HP reduced by 33. Both use NavMesh and show no runtime errors.
- Focus cycle verified as DemonBrute → DemonCaster → None → DemonBrute; enemy display names update correctly.
- Nether and End generation and enemy composition checked visually and in logs.
- HUD audits at 1280×720 and 1600×900: 0 overflow, offscreen or overlap problems in the class-selection, combat and demon tests.
- New `classes-visual`, `warrior-combat`, `archer-combat`, `mage-combat`, `archer-chain`, `mage-chain` and `demon-combat` QA runs completed with 0 logged errors.

## Earlier stability baseline

- `v0.2.0` soak test, seed `240511`: 38 rooms completed, depth 1–39, locations with 4–8 rooms and six dimension transitions. No logged QA errors.
- Real movement into an active portal, dodge invulnerability, defeat, retry, return to menu and inverted camera were verified in previous stages.

## Known limitations

- Rooms are seeded combat arenas linked sequentially, not a branching procedural dungeon graph.
- There is no experience, upgrade choice, separate class progression, loot or persistent meta-progression between application launches yet.
- Bosses, audio and final external asset packs are not implemented.
- The 240 FPS setting is a cap, not a hardware-independent performance guarantee.
- Two unused template packages remain (`collab-proxy`, `multiplayer.center`); they do not block the build.
- Enemy windup/recovery intentionally appears stationary in telemetry; this is not a navigation stall.

## Next

1. Experience rewards and a choice of upgrades after clearing a room.
2. Separate progression and unlocks for Warrior, Archer and Mage.
3. Additional class abilities and enemy attack patterns.
4. Boss encounters and a connected procedural room graph.
