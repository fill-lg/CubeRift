namespace CubeRift
{
    internal enum RelicRarity { Common, Uncommon, Rare, Epic, Legendary }

    public enum BossRelicId
    {
        RiftAmplifier,
        WardenHeart,
        WindstepPrism,
        RiftReach,
        BloodedgeCube,
        Echo,
        SwiftCog,
        Hourglass,
        HareToken,
        LongArm,
        TrueSight,
        DeepCuts,
        Finisher,
        Giantsbane,
        Breacher,
        Duel,
        FullMoon,
        Reckoning,
        TollBell,
        Atlas,
        Flask,
        FirstBrace,
        WarDrum,
        Opener,
        Watchspring,
        Relay,
        Oath,
        RiskRune,
        Footwork,
        Stitch
    }

    /// <summary>UI-ready, immutable view of a relic in a draft or active loadout.</summary>
    public sealed class BossRelicOption
    {
        public BossRelicId Id { get; private set; }
        public string Title { get; private set; }
        public string Description { get; private set; }

        public BossRelicOption(BossRelicId id, string title, string description)
        {
            Id = id;
            Title = title;
            Description = description;
        }
    }
}
