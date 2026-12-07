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
        public static string DisplayName(HeroClass heroClass) => Localization.T($"class.{heroClass.ToString().ToLowerInvariant()}.name");

        public static string Description(HeroClass heroClass) => Localization.T($"class.{heroClass.ToString().ToLowerInvariant()}.description");
    }
}
