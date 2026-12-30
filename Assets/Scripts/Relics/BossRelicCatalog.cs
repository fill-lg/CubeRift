using System.Collections.Generic;
using UnityEngine;

namespace CubeRift
{
    /// <summary>
    /// The complete run-relic pool. Every relic has a useful effect on every class;
    /// Rift Reach becomes additional Fan Volley arrows for Archer because volleys
    /// do not use an area radius.
    /// </summary>
    internal static class BossRelicCatalog
    {
        private const float AbilityDamageMultiplier = 1.20f;
        private const float MaximumHealthFraction = 0.12f;
        private const float MoveMultiplier = 1.10f;
        private const float AbilityRadiusBonus = 0.35f;
        private const int ArcherProjectileBonus = 2;
        private const float DamageMultiplier = 1.08f;

        internal const int OriginalCount = 6;
        internal static readonly IReadOnlyList<BossRelicId> AllIds =
            System.Array.AsReadOnly((BossRelicId[])System.Enum.GetValues(typeof(BossRelicId)));

        internal static RelicRarity Rarity(BossRelicId id) => id switch
        {
            BossRelicId.WardenHeart or BossRelicId.WindstepPrism or BossRelicId.LongArm or
                BossRelicId.TollBell or BossRelicId.Atlas or BossRelicId.Flask => RelicRarity.Common,
            BossRelicId.RiftAmplifier or BossRelicId.RiftReach or BossRelicId.SwiftCog or
                BossRelicId.Hourglass or BossRelicId.HareToken or BossRelicId.TrueSight => RelicRarity.Uncommon,
            BossRelicId.BloodedgeCube or BossRelicId.DeepCuts or BossRelicId.Finisher or
                BossRelicId.Giantsbane or BossRelicId.Breacher or BossRelicId.Duel => RelicRarity.Rare,
            BossRelicId.Echo or BossRelicId.FullMoon or BossRelicId.Reckoning or
                BossRelicId.FirstBrace or BossRelicId.WarDrum or BossRelicId.Opener => RelicRarity.Epic,
            BossRelicId.Watchspring or BossRelicId.Relay or BossRelicId.Oath or
                BossRelicId.RiskRune or BossRelicId.Footwork or BossRelicId.Stitch => RelicRarity.Legendary,
            _ => throw new System.ArgumentOutOfRangeException(nameof(id))
        };

        // Boss drafts contain one rare-or-better slot and two unrestricted slots.
        internal static int Weight(BossRelicId id) => 10 - 2*(int)Rarity(id);

        internal static string Key(BossRelicId id, HeroClass hero) => id switch
        {
            BossRelicId.RiftReach when hero == HeroClass.Archer => "relic.rift_reach.archer",
            BossRelicId.RiftAmplifier => "relic.rift_amplifier",
            BossRelicId.WardenHeart => "relic.warden_heart",
            BossRelicId.WindstepPrism => "relic.windstep_prism",
            BossRelicId.RiftReach => "relic.rift_reach",
            BossRelicId.BloodedgeCube => "relic.bloodedge_cube",
            BossRelicId.Echo => "relic.echo",
            BossRelicId.SwiftCog => "relic.swift_cog",
            BossRelicId.Hourglass => "relic.hourglass",
            BossRelicId.HareToken => "relic.hare_token",
            BossRelicId.LongArm => "relic.long_arm",
            BossRelicId.TrueSight => "relic.true_sight",
            BossRelicId.DeepCuts => "relic.deep_cuts",
            BossRelicId.Finisher => "relic.finisher",
            BossRelicId.Giantsbane => "relic.giantsbane",
            BossRelicId.Breacher => "relic.breacher",
            BossRelicId.Duel => "relic.duel",
            BossRelicId.FullMoon => "relic.full_moon",
            BossRelicId.Reckoning => "relic.reckoning",
            BossRelicId.TollBell => "relic.toll_bell",
            BossRelicId.Atlas => "relic.atlas",
            BossRelicId.Flask => "relic.flask",
            BossRelicId.FirstBrace => "relic.first_brace",
            BossRelicId.WarDrum => "relic.war_drum",
            BossRelicId.Opener => "relic.opener",
            BossRelicId.Watchspring => "relic.watchspring",
            BossRelicId.Relay => "relic.relay",
            BossRelicId.Oath => "relic.oath",
            BossRelicId.RiskRune => "relic.risk_rune",
            BossRelicId.Footwork => "relic.footwork",
            BossRelicId.Stitch => "relic.stitch",
            _ => throw new System.ArgumentOutOfRangeException(nameof(id))
        };

        internal static BossRelicOption CreateOption(BossRelicId id, HeroClass hero)
        {
            string key = Key(id,hero);
            return new BossRelicOption(id, Localization.T(key+".title"), Localization.T(key+".description"));
        }

        internal static HeroStatModifiers BuildModifiers(IEnumerable<BossRelicId> activeRelics, HeroClass heroClass)
        {
            HeroStatModifiers modifiers = HeroStatModifiers.Default;
            foreach (BossRelicId id in activeRelics)
            {
                switch (id)
                {
                    case BossRelicId.RiftAmplifier:
                        modifiers.AbilityDamageMultiplier *= AbilityDamageMultiplier;
                        break;
                    case BossRelicId.WardenHeart:
                        modifiers.MaximumHealthBonus += HeroClassStats.DefaultFor(heroClass).MaximumHealth * MaximumHealthFraction;
                        break;
                    case BossRelicId.WindstepPrism:
                        modifiers.MoveMultiplier *= MoveMultiplier;
                        break;
                    case BossRelicId.RiftReach:
                        if (heroClass == HeroClass.Archer)
                            modifiers.AbilityProjectileCountBonus += ArcherProjectileBonus;
                        else
                            modifiers.AbilityRadiusBonus += AbilityRadiusBonus;
                        break;
                    case BossRelicId.SwiftCog:
                        modifiers.AttackDurationMultiplier *= .85f;
                        break;
                    case BossRelicId.Hourglass:
                        modifiers.AbilityCooldownMultiplier *= .85f;
                        break;
                    case BossRelicId.HareToken:
                        modifiers.DodgeCooldownMultiplier *= .85f;
                        break;
                    case BossRelicId.LongArm:
                        if (heroClass == HeroClass.Warrior) modifiers.MeleeRadiusBonus += .35f;
                        else
                        {
                            modifiers.RangeBonus += 4f;
                            modifiers.ProjectileSpeedMultiplier *= 1.2f;
                        }
                        break;
                    case BossRelicId.BloodedgeCube:
                        modifiers.DamageMultiplier *= DamageMultiplier;
                        break;
                }
            }
            return modifiers;
        }
    }
}
