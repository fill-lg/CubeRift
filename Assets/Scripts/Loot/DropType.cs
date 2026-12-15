namespace CubeRift
{
    /// <summary>Kinds of instant loot dropped by enemies and caches. Not persistent across rooms.</summary>
    public enum DropType
    {
        SmallHeal,      // Immediate +HP
        DamageBounty,   // Temporary +damage for a short window
        Swiftness,      // Temporary +movement speed for a short window
        XPBonus,        // Bonus XP on the next kill
    }
}
