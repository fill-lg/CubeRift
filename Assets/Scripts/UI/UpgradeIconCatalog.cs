using System;
using UnityEngine;

namespace CubeRift
{
    [CreateAssetMenu(fileName = AssetName, menuName = "CubeRift/Upgrade Icon Catalog")]
    public sealed class UpgradeIconCatalog : ScriptableObject
    {
        public const string AssetName = "UpgradeIconCatalog";
        public const string ResourcePath = AssetName;
        public const int ExpectedEntryCount = 27;

        [Serializable]
        public sealed class Entry
        {
            public HeroUpgradeId Upgrade;
            public HeroClass HeroClass;
            public Sprite Icon;

            public Entry(HeroUpgradeId upgrade, HeroClass heroClass, Sprite icon)
            {
                Upgrade = upgrade;
                HeroClass = heroClass;
                Icon = icon;
            }
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        public Entry[] Entries => entries;

        public void SetEntries(Entry[] value)
        {
            entries = value ?? Array.Empty<Entry>();
        }

        public Sprite GetIcon(HeroUpgradeId upgrade, HeroClass heroClass)
        {
            if (entries == null) return null;
            for (int i = 0; i < entries.Length; i++)
            {
                Entry entry = entries[i];
                if (entry != null && entry.Upgrade == upgrade && entry.HeroClass == heroClass)
                    return entry.Icon;
            }
            return null;
        }
    }
}
