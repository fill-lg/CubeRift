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

        internal static readonly IReadOnlyList<BossRelicId> AllIds = new[]
        {
            BossRelicId.RiftAmplifier,
            BossRelicId.WardenHeart,
            BossRelicId.WindstepPrism,
            BossRelicId.RiftReach,
            BossRelicId.BloodedgeCube
        };

        internal static BossRelicOption CreateOption(BossRelicId id, HeroClass heroClass)
        {
            switch (id)
            {
                case BossRelicId.RiftAmplifier:
                    return new BossRelicOption(id, "RIFT AMPLIFIER", "+20% RMB ability damage");
                case BossRelicId.WardenHeart:
                    return new BossRelicOption(id, "WARDEN HEART",
                        "+12% base maximum HP  -  heal the HP gained");
                case BossRelicId.WindstepPrism:
                    return new BossRelicOption(id, "WINDSTEP PRISM", "+10% movement speed");
                case BossRelicId.RiftReach:
                    return heroClass == HeroClass.Archer
                        ? new BossRelicOption(id, "SPLIT VOLLEY", "+2 FAN VOLLEY arrows")
                        : new BossRelicOption(id, "RIFT REACH", "+0.35 m RMB ability radius");
                default:
                    return new BossRelicOption(id, "BLOODEDGE CUBE", "+8% basic, RMB and E damage");
            }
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
                    case BossRelicId.BloodedgeCube:
                        modifiers.DamageMultiplier *= DamageMultiplier;
                        break;
                }
            }
            return modifiers;
        }
    }
}
