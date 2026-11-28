using UnityEngine;

namespace CubeRift
{
    public enum EnemyArchetype
    {
        OrcGuard,
        OrcBrute,
        DemonCaster,
        DemonBrute
    }

    public sealed class EnemyUnit : MonoBehaviour
    {
        [SerializeField] private EnemyArchetype archetype;
        [SerializeField] private string displayName = "ORC / RUIN GUARD";

        public EnemyArchetype Archetype => archetype;
        public string DisplayName => displayName;

        public void Configure(EnemyArchetype kind, string title)
        {
            archetype = kind;
            displayName = title;
        }
    }
}
