# Progress

## Done

- Unity `6000.0.72f1`, active Personal licence, URP, Input System, Cinemachine `3.1.8`, AI Navigation `2.0.12`, uGUI/TextMeshPro.
- Three selectable heroes with persistent selection across in-app scene restarts: Warrior, Archer and Mage. Title buttons and keys 1/2/3 configure health, movement, attacks, model and animation.
- Warrior: 120 HP, 5.5 m/s, 25 melee damage. Archer: 90 HP, 5.9 m/s, 18 projectile damage and 22 m range. Mage: 85 HP, 5.2 m/s, 34 projectile damage, 18 m range and 2.15 m splash radius.
- Warrior RMB `Whirlwind`: 6 s cooldown, 1.6× attack damage to all enemies in a 3.4 m base radius. Wide Arc expands this radius.
- Archer RMB `Fan Volley`: 5 s cooldown, five real arrows in a 28-degree spread at 0.8× attack damage each and 1.1× projectile speed. Progression modifies arrow speed, range and damage.
- Mage RMB `Rift Nova`: 7 s cooldown, 1.35× attack damage in a 3.6 m base radius at the target or a forward fallback point. Expanding Void expands this radius.
- Active abilities use a 0.2 s cast impact, class animation and `HeroAbilityEffect` rune rings, energy shards and light. They are blocked during basic attacks, dodge and cooldown.
- HUD shows ability name, remaining cooldown and an independent fill bar. Title class cards and control hints describe RMB abilities.
- `HeroProgression` stores independent level, experience, pending choices and modifiers for each class during a run. New runs and application launches do not preserve this progression as meta-progression.
- Enemy XP rewards: Orc Guard 30, Orc Brute 45, Demon Caster 35 and Demon Brute 50. Room-clear bonus is `20 + 5 × (depth - 1)` XP. Excess XP carries into later levels.
- Level thresholds begin at 60 XP and grow by about 30%, rounded to 5 XP. Every level grants one mandatory three-card draft after the room is cleared.
- Every draft guarantees one class special: Warrior gains +0.20 m melee radius, Archer gains +20% projectile speed and +2 m range, Mage gains +0.45 m splash radius. These bonuses stack.
- Shared upgrades: +18% damage, +15 maximum HP with a 15 HP heal, +8% movement speed with faster dodge recovery, and 10% faster attack recovery. Multiplicative cooldown modifiers have safety floors.
- Upgrade state pauses play and keeps the room exit closed until a card is chosen by click or keys 1/2/3. HUD displays class, level, current/next-level XP and an XP bar.
- `CombatProjectile` supports hero/enemy ownership, direct hits, area damage, arrows, arcane bolts and fireballs. Opponent filtering prevents friendly fire.
- `HeroAppearance` switches articulated warrior/archer/mage rigs. Class visuals include hoods, bow, quiver, robe, staff, crystal and class-specific materials.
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

## Verified in v0.5.0

- Warrior Whirlwind hits both initial Orcs for 40 damage each: HP 100 → 60. Its cooldown is 6 s and a second RMB press during recovery does not increase the use count.
- Archer Fan Volley spawns five real arrows in a 28-degree spread at 29.7 m/s. Three arrows hit the focused Orc: HP 100 → 85.6 → 71.2 → 56.8. Its cooldown is 5 s.
- Mage Rift Nova hits the focused Orc for 45.9 damage: HP 100 → 54.1. Its cooldown is 7 s and its 3.6 m base radius is visible in the reviewed effect frame.
- RMB cooldown text and fill remain readable at 1280×720 and 1600×900 with 0 HUD problems. Class title descriptions and control hints were reviewed visually.
- Warrior basic melee regression: Orc HP 100 → 75 → 50 → 25. Mage full-location regression: all four upgrades, portal entry and End room 1/5 complete with `errors_logged=0`.
- Final Windows build: succeeded, 0 errors and 0 build warnings; executable about 97 MB before compression.
- Warrior, Archer and Mage each complete the first location through rooms 1/4, 2/4, 3/4 and 4/4, choose upgrades, open the final portal and enter location 2, room 1/5. Each reaches level 5.
- Warrior real-input melee: Orc HP 100 → 75 → 50 → 25; Orc attacks reduce player HP correctly.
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

- Rooms are seeded combat arenas linked sequentially, not a branching procedural dungeon graph.
- Progression is run-based; there is no persistent meta-progression between application launches, loot or unlock tree yet.
- Only one active ability per class is implemented; additional ability slots, bosses, audio and final external asset packs are not implemented.
- The 240 FPS setting is a cap, not a hardware-independent performance guarantee.
- Two unused template packages remain (`collab-proxy`, `multiplayer.center`); they do not block the build.
- Enemy windup/recovery intentionally appears stationary in telemetry; this is not a navigation stall.

## Next

1. More varied enemy attack patterns and elite modifiers.
2. Additional run modifiers and ability-focused upgrades.
3. Persistent class unlocks and meta-progression between runs.
4. Boss encounters and a connected procedural room graph.
