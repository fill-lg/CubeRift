using System;
using UnityEngine;

namespace CubeRift
{
    [Serializable]
    public struct HeroClassStats
    {
        public string AbilityName;
        [Min(0.1f)] public float MoveSpeed;
        [Min(0.05f)] public float AttackDuration;
        [Min(0f)] public float AttackDamage;
        [Min(0.1f)] public float AttackRange;
        [Min(1f)] public float MaximumHealth;
        [Min(0.1f)] public float ProjectileSpeed;
        [Min(0.1f)] public float MeleeRadius;
        [Min(0f)] public float SplashRadius;
        [Min(0.1f)] public float DodgeCooldown;
        [Min(0.1f)] public float AbilityCooldown;
        [Min(0f)] public float AbilityDamageMultiplier;
        [Min(0f)] public float AbilityBaseRadius;
        [Min(1)] public int AbilityProjectileCount;
        [Min(0.01f)] public float AttackHitTime;
        [Min(0.05f)] public float ActingMoveMultiplier;

        public static HeroClassStats DefaultFor(HeroClass heroClass)
        {
            if (heroClass == HeroClass.Archer) return new HeroClassStats
            {
                AbilityName = "FAN VOLLEY", MoveSpeed = 5.9f, AttackDuration = 0.44f,
                AttackDamage = 18f, AttackRange = 22f, MaximumHealth = 90f, ProjectileSpeed = 27f,
                MeleeRadius = 1.25f, SplashRadius = 0f, DodgeCooldown = 1.1f,
                AbilityCooldown = 5f, AbilityDamageMultiplier = 0.8f, AbilityBaseRadius = 0f,
                AbilityProjectileCount = 5, AttackHitTime = 0.22f, ActingMoveMultiplier = 0.7f
            };
            if (heroClass == HeroClass.Mage) return new HeroClassStats
            {
                AbilityName = "RIFT NOVA", MoveSpeed = 5.2f, AttackDuration = 0.72f,
                AttackDamage = 34f, AttackRange = 18f, MaximumHealth = 85f, ProjectileSpeed = 17f,
                MeleeRadius = 1.25f, SplashRadius = 2.15f, DodgeCooldown = 1.1f,
                AbilityCooldown = 7f, AbilityDamageMultiplier = 1.35f, AbilityBaseRadius = 1.45f,
                AbilityProjectileCount = 5, AttackHitTime = 0.22f, ActingMoveMultiplier = 0.7f
            };
            return new HeroClassStats
            {
                AbilityName = "WHIRLWIND", MoveSpeed = 5.5f, AttackDuration = 0.42f,
                AttackDamage = 25f, AttackRange = 2.4f, MaximumHealth = 120f, ProjectileSpeed = 27f,
                MeleeRadius = 1.25f, SplashRadius = 0f, DodgeCooldown = 1.1f,
                AbilityCooldown = 6f, AbilityDamageMultiplier = 1.6f, AbilityBaseRadius = 2.15f,
                AbilityProjectileCount = 5, AttackHitTime = 0.16f, ActingMoveMultiplier = 0.45f
            };
        }
    }

    [CreateAssetMenu(fileName = "HeroClass", menuName = "CubeRift/Hero Class Definition")]
    public sealed class HeroClassDefinition : ScriptableObject
    {
        [SerializeField] private HeroClass heroClass;
        [SerializeField] private HeroClassStats stats;

        public HeroClass Class => heroClass;
        public HeroClassStats Stats => stats;

        public void Configure(HeroClass kind)
        {
            heroClass = kind;
            stats = HeroClassStats.DefaultFor(kind);
        }
    }
}
