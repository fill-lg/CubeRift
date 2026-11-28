# Progress

## Done

- Unity `6000.0.72f1`, active Personal licence, URP, Input System, Cinemachine `3.1.8`, AI Navigation `2.0.12`, uGUI/TextMeshPro.
- Three selectable heroes with persistent selection across in-app scene restarts: Warrior, Archer and Mage. Title buttons and keys 1/2/3 configure health, movement, attacks, model and animation.
- Warrior: 120 HP, 5.5 m/s, 25 melee damage. Archer: 90 HP, 5.9 m/s, 18 projectile damage and 22 m range. Mage: 85 HP, 5.2 m/s, 34 projectile damage, 18 m range and 2.15 m splash radius.
- Warrior RMB `Whirlwind`: 6 s cooldown, 1.6× attack damage to all enemies in a 3.4 m base radius. Wide Arc expands this radius. `Cyclone Mastery` adds 0.35 m radius and removes 0.5 s cooldown.
- Archer RMB `Fan Volley`: 5 s cooldown, five real arrows in a 28-degree spread at 0.8× attack damage each and 1.1× projectile speed. Progression modifies arrow speed, range and damage. `Volley Mastery` adds two arrows and removes 0.4 s cooldown; any arrow count uses a symmetric 7-degree step.
- Mage RMB `Rift Nova`: 7 s cooldown, 1.35× attack damage in a 3.6 m base radius at the target or a forward fallback point. Expanding Void expands this radius. `Nova Mastery` multiplies ability damage by 1.25 and removes 0.6 s cooldown.
- Active abilities use a 0.2 s cast impact, class animation and `HeroAbilityEffect` rune rings, energy shards and light. They are blocked during basic attacks, dodge and cooldown. Final ability cooldown cannot fall below 2 s.
- HUD shows ability name, remaining cooldown and an independent fill bar. Title class cards and control hints describe RMB abilities.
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
- Inverted vertical camera input, 240 FPS cap with vSync disabled, and pull-forward camera deocclusion.
- Repeatable editor scene generator and isolated visual helpers: `BuildPrototype`, `PrototypeVisualUpgrade`, `PrototypeClassVisuals`.
- Windows release executable and launcher.
- QA-only accelerated room clearing, transitions, deterministic `riftelite` promotion, `riftgrant [HeroUpgradeId]` modifier grants and isolated meta-rank grants/resets in the inert-unless-invoked `QaPlaytest` runner. Upgrade grants use the normal `HeroProgression.GrantUpgrade` path.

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

- Rooms are seeded combat arenas linked sequentially, not a branching procedural dungeon graph.
- Persistent class ranks are implemented, but there is no loot or broader unlock tree yet.
- Only one active ability per class is implemented; additional ability slots, bosses, audio and final external asset packs are not implemented.
- The 240 FPS setting is a cap, not a hardware-independent performance guarantee.
- Two unused template packages remain (`collab-proxy`, `multiplayer.center`); they do not block the build.
- Enemy windup/recovery intentionally appears stationary in telemetry; this is not a navigation stall.

## Next

1. Boss encounters and a connected procedural room graph.
2. More enemy archetypes and coordinated squad behaviours.
3. Additional active ability slots, loot and audio.
