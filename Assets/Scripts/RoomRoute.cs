using System;

namespace CubeRift
{
    public enum RoomRouteType
    {
        Battle,
        Elite,
        Recovery
    }

    [Serializable]
    public sealed class RoomRouteOption
    {
        internal const int EntryHealing = 15;
        internal const int SanctuaryHealingPercent = 30;

        internal static int SquadSize(RoomRouteType type, int room, int location) =>
            type == RoomRouteType.Recovery ? 1 : Math.Min(RoomPlan.Capacity, 2 + (room - 1) / 2 +
                (location - 1) / 2 + (type == RoomRouteType.Elite ? 1 : 0));

        internal static int BossHealth(RoomRouteType type, int depth, int location) =>
            UnityEngine.Mathf.RoundToInt((620f + (depth - 1) * 35f + (location - 1) * 140f) *
                (type == RoomRouteType.Elite ? 1.25f : type == RoomRouteType.Recovery ? .85f : 1f));

        public RoomRouteType Type;
        public string Title;
        public string Description;
        public string Reward;
        public bool IsAvailable { get; private set; }

        public RoomRouteOption(RoomRouteType type, string title, string description, string reward, bool isAvailable = true)
        {
            Type = type;
            Title = title;
            Description = description;
            Reward = reward;
            IsAvailable = isAvailable;
        }

        public static RoomRouteOption[] Draft(bool sanctuaryAvailable = true) => new[]
        {
            new RoomRouteOption(RoomRouteType.Battle, "RIFT PATH", "A standard enemy squad in the next room.", "STANDARD XP"),
            new RoomRouteOption(RoomRouteType.Elite, "ELITE HUNT", "Ash Chieftain and elite guards. In a boss room the boss gains 25% HP.", "+60% XP  -  HIGH RISK"),
            new RoomRouteOption(RoomRouteType.Recovery, "SANCTUARY", "One weakened enemy, or a 15% weaker boss. Restore 30% maximum HP now.", "-40% XP  -  RECOVER", sanctuaryAvailable)
        };

        public static float RewardMultiplier(RoomRouteType type)
        {
            switch (type)
            {
                case RoomRouteType.Elite: return 1.6f;
                case RoomRouteType.Recovery: return 0.6f;
                default: return 1f;
            }
        }

        public static string TitleKey(RoomRouteType type)
        {
            switch (type)
            {
                case RoomRouteType.Elite: return "route.elite.title";
                case RoomRouteType.Recovery: return "route.recovery.title";
                default: return "route.battle.title";
            }
        }

        public static string DescriptionKey(RoomRouteType type)
        {
            switch (type)
            {
                case RoomRouteType.Elite: return "route.elite.description";
                case RoomRouteType.Recovery: return "route.recovery.description";
                default: return "route.battle.description";
            }
        }

        public static string RewardKey(RoomRouteType type)
        {
            switch (type)
            {
                case RoomRouteType.Elite: return "route.elite.reward";
                case RoomRouteType.Recovery: return "route.recovery.reward";
                default: return "route.battle.reward";
            }
        }
    }
}
