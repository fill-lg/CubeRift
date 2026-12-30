using System;
using UnityEngine;

namespace CubeRift
{
    [Serializable]
    public struct EnemyArchetypeStats
    {
        public string DisplayName;
        public string ObjectName;
        [Min(1f)] public float MaximumHealth;
        [Min(1f)] public float AttackDamage;
        [Min(0.1f)] public float MoveSpeed;
        [Min(0.4f)] public float WindupDuration;
        [Min(0.1f)] public float MaximumMoveSpeed;
        [Min(0.1f)] public float VisualScale;

        public static EnemyArchetypeStats DefaultFor(EnemyArchetype archetype)
        {
            switch (archetype)
            {
                case EnemyArchetype.OrcBrute:
                    return new EnemyArchetypeStats
                    {
                        DisplayName = "ORC / BRUTE", ObjectName = "Orc_Brute", MaximumHealth = 140f,
                        AttackDamage = 25f, MoveSpeed = 3.9f, WindupDuration = 1f,
                        MaximumMoveSpeed = 5.1f, VisualScale = 1.12f
                    };
                case EnemyArchetype.DemonCaster:
                    return new EnemyArchetypeStats
                    {
                        DisplayName = "DEMON / RIFT CASTER", ObjectName = "DemonCaster", MaximumHealth = 85f,
                        AttackDamage = 16f, MoveSpeed = 3.8f, WindupDuration = 1.05f,
                        MaximumMoveSpeed = 4.4f, VisualScale = 1f
                    };
                case EnemyArchetype.DemonBrute:
                    return new EnemyArchetypeStats
                    {
                        DisplayName = "DEMON / RIFT BRUTE", ObjectName = "DemonBrute", MaximumHealth = 180f,
                        AttackDamage = 28f, MoveSpeed = 3.45f, WindupDuration = 1.15f,
                        MaximumMoveSpeed = 4.6f, VisualScale = 1f
                    };
                case EnemyArchetype.ShieldSupport:
                    return new EnemyArchetypeStats
                    {
                        DisplayName = "WARDEN / SHIELD SUPPORT", ObjectName = "ShieldSupport", MaximumHealth = 90f,
                        AttackDamage = 12f, MoveSpeed = 3.6f, WindupDuration = 0.9f,
                        MaximumMoveSpeed = 4.5f, VisualScale = 0.96f
                    };
                case EnemyArchetype.Flanker:
                    return new EnemyArchetypeStats
                    {
                        DisplayName = "STALKER / RIFT FLANKER", ObjectName = "Flanker", MaximumHealth = 80f,
                        AttackDamage = 16f, MoveSpeed = 6.8f, WindupDuration = 0.55f,
                        MaximumMoveSpeed = 7.5f, VisualScale = 0.92f
                    };
                default:
                    return new EnemyArchetypeStats
                    {
                        DisplayName = "ORC / RUIN GUARD", ObjectName = "Orc", MaximumHealth = 100f,
                        AttackDamage = 20f, MoveSpeed = 3.4f, WindupDuration = 0.85f,
                        MaximumMoveSpeed = 4.4f, VisualScale = 1f
                    };
            }
        }
    }

    [CreateAssetMenu(fileName = "EnemyArchetype", menuName = "CubeRift/Enemy Archetype Definition")]
    public sealed class EnemyArchetypeDefinition : ScriptableObject
    {
        [SerializeField] private EnemyArchetype archetype;
        [SerializeField] private EnemyArchetypeStats stats;

        public EnemyArchetype Archetype => archetype;
        public EnemyArchetypeStats Stats => stats;

        public void Configure(EnemyArchetype kind)
        {
            archetype = kind;
            stats = EnemyArchetypeStats.DefaultFor(kind);
        }
    }
}
