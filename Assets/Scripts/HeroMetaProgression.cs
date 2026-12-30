using System;
using System.IO;
using UnityEngine;

namespace CubeRift
{
    [Serializable]
    public sealed class HeroMetaClassData
    {
        public int Rank = 1;
        public int Experience;
        public int TotalExperience;
        public int Kills;
        public int Rooms;
        public int BestDepth = 1;
        public int OwnedOutfits; // Bit zero covers the first of five alternate models.
        public int EquippedOutfit;
    }

    [Serializable]
    public sealed class HeroMetaSaveData
    {
        public int Version = 1;
        public int Sparks;
        public System.Collections.Generic.List<BossReceipt> BossReceipts = new System.Collections.Generic.List<BossReceipt>();
        public HeroMetaClassData Warrior = new HeroMetaClassData();
        public HeroMetaClassData Archer = new HeroMetaClassData();
        public HeroMetaClassData Mage = new HeroMetaClassData();
    }

    public struct HeroMetaSnapshot
    {
        public int Rank;
        public int Experience;
        public int TotalExperience;
        public int Kills;
        public int Rooms;
        public int BestDepth;

        public int NextRankExperience => HeroMetaProgression.ExperienceForNextRank(Rank);
        public float ExperienceRatio => Rank >= HeroMetaProgression.MaxRank ? 1f :
            Mathf.Clamp01((float)Experience / NextRankExperience);
    }

    public struct HeroMetaPerk
    {
        public string Name;
        public string Description;

        public HeroMetaPerk(string name, string description)
        {
            Name = name;
            Description = description;
        }
    }

    /// <summary>
    /// Persistent, per-class profile. Run upgrades remain in HeroProgression; this profile is
    /// loaded once per application and saved atomically after every earned reward.
    /// QA players use an isolated profile under -qaOut unless -qaMetaSave explicitly supplies
    /// a shared test path, so automated runs never modify the player's real progression.
    /// </summary>
    public static partial class HeroMetaProgression
    {
        public const int MaxRank = 5;
        private const int SaveVersion = 1;
        private static HeroMetaSaveData data;
        private static string savePath;
        private static SaveFile storage;

        public static string CurrentSavePath
        {
            get { EnsureLoaded(); return savePath; }
        }

        public static int ExperienceForNextRank(int rank)
        {
            if (rank >= MaxRank) return 0;
            if (rank <= 1) return 80;
            if (rank == 2) return 150;
            if (rank == 3) return 220;
            return 300;
        }

        public static HeroMetaSnapshot Snapshot(HeroClass heroClass)
        {
            EnsureLoaded();
            HeroMetaClassData source = ClassData(heroClass);
            return new HeroMetaSnapshot
            {
                Rank = source.Rank,
                Experience = source.Experience,
                TotalExperience = source.TotalExperience,
                Kills = source.Kills,
                Rooms = source.Rooms,
                BestDepth = source.BestDepth
            };
        }

        public static HeroStatModifiers GetModifiers(HeroClass heroClass)
        {
            HeroMetaSnapshot profile = Snapshot(heroClass);
            HeroStatModifiers modifiers = HeroStatModifiers.Default;
            if (profile.Rank >= 2) modifiers.DamageMultiplier = 1.08f;
            if (profile.Rank >= 3)
            {
                if (heroClass == HeroClass.Warrior) modifiers.MaximumHealthBonus = 15f;
                else if (heroClass == HeroClass.Archer) modifiers.RangeBonus = 2f;
                else modifiers.MaximumHealthBonus = 12f;
            }
            if (profile.Rank >= 4)
                modifiers.AbilityCooldownReduction = heroClass == HeroClass.Warrior ? 0.4f :
                    heroClass == HeroClass.Archer ? 0.35f : 0.5f;
            if (profile.Rank >= 5) modifiers.MoveMultiplier = 1.05f;
            return modifiers;
        }

        public static HeroMetaPerk PerkForRank(HeroClass heroClass, int rank)
        {
            switch (rank)
            {
                case 2:
                    return new HeroMetaPerk(heroClass == HeroClass.Warrior ? "TEMPERED EDGE" :
                        heroClass == HeroClass.Archer ? "KEEN ARROWS" : "RIFT ATTUNEMENT",
                        "+8% BASIC AND ABILITY DAMAGE");
                case 3:
                    if (heroClass == HeroClass.Warrior) return new HeroMetaPerk("BULWARK", "+15 MAXIMUM HP");
                    if (heroClass == HeroClass.Archer) return new HeroMetaPerk("LONGSHOT", "+2 M ATTACK RANGE");
                    return new HeroMetaPerk("DEEP RESERVES", "+12 MAXIMUM HP");
                case 4:
                    return new HeroMetaPerk(heroClass == HeroClass.Warrior ? "WHIRLWIND CORE" :
                        heroClass == HeroClass.Archer ? "VOLLEY CORE" : "NOVA CORE",
                        heroClass == HeroClass.Warrior ? "-0.4 S ABILITY COOLDOWN" :
                        heroClass == HeroClass.Archer ? "-0.35 S ABILITY COOLDOWN" : "-0.5 S ABILITY COOLDOWN");
                case 5:
                    return new HeroMetaPerk(heroClass == HeroClass.Warrior ? "WARPATH" :
                        heroClass == HeroClass.Archer ? "WINDRUNNER" : "RIFTWALKER", "+5% MOVEMENT SPEED");
                default:
                    return new HeroMetaPerk("NO PERK", "REACH RANK 2 TO UNLOCK A PERMANENT BONUS");
            }
        }

        public static string UnlockedSummary(HeroClass heroClass)
        {
            HeroMetaSnapshot profile = Snapshot(heroClass);
            if (profile.Rank <= 1) return "NO PERMANENT PERKS YET";
            HeroMetaPerk latest = PerkForRank(heroClass, profile.Rank);
            return profile.Rank >= MaxRank ? $"ALL 4 PERKS  -  {latest.Name}" : $"{latest.Name}  -  {latest.Description}";
        }

        public static string NextUnlockSummary(HeroClass heroClass)
        {
            HeroMetaSnapshot profile = Snapshot(heroClass);
            if (profile.Rank >= MaxRank) return "MAX RANK REACHED";
            HeroMetaPerk next = PerkForRank(heroClass, profile.Rank + 1);
            return $"RANK {profile.Rank + 1}  -  {next.Name}: {next.Description}";
        }

        public static int RecordKill(HeroClass heroClass, int amount, int depth)
        {
            EnsureLoaded();
            HeroMetaClassData profile = ClassData(heroClass);
            int previousRank = profile.Rank;
            profile.Kills++;
            profile.BestDepth = Mathf.Max(profile.BestDepth, depth);
            AddExperience(heroClass, profile, amount, "KILL");
            SaveLoaded();
            return previousRank;
        }

        public static int RecordRoomClear(HeroClass heroClass, int amount, int depth)
        {
            EnsureLoaded();
            HeroMetaClassData profile = ClassData(heroClass);
            int previousRank = profile.Rank;
            profile.Rooms++;
            profile.BestDepth = Mathf.Max(profile.BestDepth, depth);
            AddExperience(heroClass, profile, amount, "ROOM");
            SaveLoaded();
            return previousRank;
        }

        // Used only by the QA-only riftmetagrant command through HeroProgression.
        public static int GrantExperienceForQa(HeroClass heroClass, int amount)
        {
            EnsureLoaded();
            HeroMetaClassData profile = ClassData(heroClass);
            int previousRank = profile.Rank;
            AddExperience(heroClass, profile, amount, "QA");
            SaveLoaded();
            return previousRank;
        }

        // Used only by the QA-only riftmetareset command through HeroProgression.
        public static void ResetForQa()
        {
            EnsureLoaded();
            data = NewSave();
            SaveLoaded();
            Debug.Log("META PROFILE RESET: all classes returned to rank 1 (QA-only)");
        }

        private static void AddExperience(HeroClass heroClass, HeroMetaClassData profile, int amount, string source)
        {
            if (amount <= 0) return;
            int previousRank = profile.Rank;
            profile.TotalExperience = SafeAdd(profile.TotalExperience, amount);
            if (profile.Rank < MaxRank) profile.Experience = SafeAdd(profile.Experience, amount);
            while (profile.Rank < MaxRank && profile.Experience >= ExperienceForNextRank(profile.Rank))
            {
                profile.Experience -= ExperienceForNextRank(profile.Rank);
                profile.Rank++;
            }
            if (profile.Rank >= MaxRank) profile.Experience = 0;
            for (int rank = previousRank + 1; rank <= profile.Rank; rank++)
            {
                HeroMetaPerk perk = PerkForRank(heroClass, rank);
                Debug.Log($"META RANK UP: class={heroClass} rank={rank} perk={perk.Name} description={perk.Description}");
            }
            Debug.Log($"META XP: class={heroClass} source={source} amount={amount} rank={profile.Rank} " +
                $"xp={profile.Experience}/{ExperienceForNextRank(profile.Rank)} total={profile.TotalExperience} " +
                $"kills={profile.Kills} rooms={profile.Rooms} best={profile.BestDepth}");
        }

        private static int SafeAdd(int value, int amount)
        {
            long result = (long)Math.Max(0, value) + Math.Max(0, amount);
            return result >= int.MaxValue ? int.MaxValue : (int)result;
        }

        private static HeroMetaClassData ClassData(HeroClass heroClass)
        {
            if (heroClass == HeroClass.Archer) return data.Archer;
            if (heroClass == HeroClass.Mage) return data.Mage;
            return data.Warrior;
        }

        private static HeroMetaSaveData NewSave() => new HeroMetaSaveData { Version = SaveVersion };

        private static HeroMetaSaveData Decode(string json)
        {
            // Unity can create nested objects for absent fields. Sentinels distinguish
            // an incomplete v1 profile from a valid, untouched rank-one class.
            var profile = new HeroMetaSaveData { Version = int.MinValue };
            profile.Warrior.Rank = profile.Archer.Rank = profile.Mage.Rank = int.MinValue;
            JsonUtility.FromJsonOverwrite(json, profile);
            if (profile.Version == int.MinValue) return null;
            if (profile.Version != SaveVersion)
                throw new NotSupportedException($"Unsupported meta-progression version {profile.Version}");
            if (profile.Warrior == null || profile.Archer == null || profile.Mage == null ||
                profile.Warrior.Rank == int.MinValue || profile.Archer.Rank == int.MinValue ||
                profile.Mage.Rank == int.MinValue) return null;
            profile.Sparks = Math.Max(0, profile.Sparks);
            profile.BossReceipts ??= new System.Collections.Generic.List<BossReceipt>();
            Validate(profile.Warrior);
            Validate(profile.Archer);
            Validate(profile.Mage);
            return profile;
        }

        private static void EnsureLoaded()
        {
            if (data != null) return;
            savePath = ResolveSavePath();
            storage = new SaveFile(savePath, message => Debug.LogWarning("META SAVE " + message));
            data = storage.Load(Decode);
            if (data == null)
            {
                data = NewSave();
                SaveLoaded();
            }
            Debug.Log($"META PROFILE LOADED: path={savePath} writable={storage.CanWrite} " +
                $"warrior={data.Warrior.Rank}:{data.Warrior.Experience} archer={data.Archer.Rank}:{data.Archer.Experience} mage={data.Mage.Rank}:{data.Mage.Experience}");
        }

        private static void Validate(HeroMetaClassData profile)
        {
            profile.Rank = Mathf.Clamp(profile.Rank, 1, MaxRank);
            profile.TotalExperience = Math.Max(0, profile.TotalExperience);
            if (profile.OwnedOutfits < 0) profile.OwnedOutfits = 0;
            if (!Owns(profile, profile.EquippedOutfit)) profile.EquippedOutfit = 0;
            profile.Kills = Math.Max(0, profile.Kills);
            profile.Rooms = Math.Max(0, profile.Rooms);
            profile.BestDepth = Math.Max(1, profile.BestDepth);
            int required = ExperienceForNextRank(profile.Rank);
            profile.Experience = profile.Rank >= MaxRank ? 0 : Mathf.Clamp(profile.Experience, 0, Math.Max(0, required - 1));
        }

        private static bool SaveLoaded()
        {
            if (!storage.CanWrite) return false;
            try
            {
                storage.Write(JsonUtility.ToJson(data, true));
                Debug.Log($"META SAVED: path={savePath}");
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError($"META SAVE ERROR: {exception.Message}");
                return false;
            }
        }

        private static string ResolveSavePath()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            bool qa = HasArgument(arguments, "-qaSteps") || HasArgument(arguments, "-qaStepsFile");
            if (!qa) return Path.Combine(Application.persistentDataPath, "meta-progression-v1.json");
            string explicitPath = ArgumentValue(arguments, "-qaMetaSave");
            if (!string.IsNullOrEmpty(explicitPath)) return Path.GetFullPath(explicitPath);
            string output = ArgumentValue(arguments, "-qaOut");
            if (!string.IsNullOrEmpty(output)) return Path.Combine(Path.GetFullPath(output), "meta-progression.json");
            return Path.Combine(Directory.GetCurrentDirectory(), "QA", "meta-" + Guid.NewGuid().ToString("N") + ".json");
        }

        private static bool HasArgument(string[] arguments, string name)
        {
            foreach (string argument in arguments)
                if (string.Equals(argument, name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static string ArgumentValue(string[] arguments, string name)
        {
            for (int i = 0; i < arguments.Length - 1; i++)
                if (string.Equals(arguments[i], name, StringComparison.OrdinalIgnoreCase)) return arguments[i + 1];
            return null;
        }

        public static string QaTel(HeroClass heroClass)
        {
            HeroMetaSnapshot profile = Snapshot(heroClass);
            return $"meta_rank={profile.Rank} meta_xp={profile.Experience}/{profile.NextRankExperience} " +
                $"meta_total={profile.TotalExperience} meta_kills={profile.Kills} meta_rooms={profile.Rooms} " +
                $"meta_best={profile.BestDepth} meta_perk={UnlockedSummary(heroClass)}";
        }
    }
}
