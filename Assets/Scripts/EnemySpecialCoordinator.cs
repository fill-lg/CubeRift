using UnityEngine;

namespace CubeRift
{
    /// <summary>Per-room arbitration for highly visible squad actions, never ordinary attacks.</summary>
    [DisallowMultipleComponent]
    public sealed class EnemySpecialCoordinator : MonoBehaviour
    {
        private Object activeOwner;
        private float nextSpecialTime;

        public bool HasActiveSpecial => activeOwner != null;
        public string ActiveOwnerName => activeOwner != null ? activeOwner.name : "None";
        public int StartedCount { get; private set; }
        public int ReleasedCount { get; private set; }
        public int RejectedCount { get; private set; }

        public bool TryBeginSpecial(Object requester)
        {
            if (requester == null || (activeOwner != null && activeOwner != requester) || Time.time < nextSpecialTime)
            {
                RejectedCount++;
                return false;
            }
            activeOwner = requester;
            StartedCount++;
            return true;
        }

        public void EndSpecial(Object requester)
        {
            if (activeOwner != requester) return;
            activeOwner = null;
            nextSpecialTime = Time.time + 0.35f;
            ReleasedCount++;
        }

        public string QaTel() => $"special_owner={ActiveOwnerName} special_started={StartedCount} special_released={ReleasedCount} special_rejected={RejectedCount} cooldown={Mathf.Max(0f, nextSpecialTime - Time.time):0.00}";
    }
}
