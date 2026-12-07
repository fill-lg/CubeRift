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
            new RoomRouteOption(RoomRouteType.Battle, "RIFT PATH", "A standard enemy squad in the next room.", "STANDARD XP  -  +15 HP ON ENTRY"),
            new RoomRouteOption(RoomRouteType.Elite, "ELITE HUNT", "Two additional enemies. Every opponent is elite; a final-room boss gains 25% HP.", "+60% XP  -  HIGH RISK"),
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
