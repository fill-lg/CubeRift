namespace CubeRift
{
    public enum BossRelicId
    {
        RiftAmplifier,
        WardenHeart,
        WindstepPrism,
        RiftReach,
        BloodedgeCube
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
