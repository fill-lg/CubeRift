namespace CubeRift
{
    public enum HeroClass
    {
        Warrior,
        Archer,
        Mage
    }

    public static class HeroClassInfo
    {
        public static string DisplayName(HeroClass heroClass) => heroClass.ToString().ToUpperInvariant();

        public static string Description(HeroClass heroClass)
        {
            switch (heroClass)
            {
                case HeroClass.Archer:
                    return "ARCHER  -  90 HP  -  FAST ARROWS  -  LONG RANGE\nKeep moving and pick off targets before they get close.";
                case HeroClass.Mage:
                    return "MAGE  -  85 HP  -  ARCANE BLAST  -  AREA DAMAGE\nSlow, powerful projectiles damage clustered enemies.";
                default:
                    return "WARRIOR  -  120 HP  -  SWORD  -  CLOSE COMBAT\nDurable melee fighter with a fast dodge and wide strikes.";
            }
        }
    }
}
