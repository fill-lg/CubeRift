using System;
using System.Collections.Generic;
using UnityEngine;

namespace CubeRift
{
    public enum HeroUpgradeId { Power, Vitality, Swiftness, Haste, RiftFury, RiftAlacrity, RiftSiphon, AbilityMastery, ClassSpecial, KeenEye }

    public struct HeroStatModifiers
    {
        public float DamageMultiplier;
        public float MoveMultiplier;
        public float AttackDurationMultiplier;
        public float DodgeCooldownMultiplier;
        public float ProjectileSpeedMultiplier;
        public float MaximumHealthBonus;
        public float MeleeRadiusBonus;
        public float RangeBonus;
        public float SplashRadiusBonus;
        public float AbilityCooldownMultiplier;
        public float AbilityCooldownReduction;
        public float AbilityDamageMultiplier;
        public float AbilityRadiusBonus;
        public int AbilityProjectileCountBonus;
        public float KillHealing;

        public static HeroStatModifiers Default => new HeroStatModifiers
        {
            DamageMultiplier = 1f,
            MoveMultiplier = 1f,
            AttackDurationMultiplier = 1f,
            DodgeCooldownMultiplier = 1f,
            ProjectileSpeedMultiplier = 1f,
            AbilityCooldownMultiplier = 1f,
            AbilityDamageMultiplier = 1f
        };
    }

    public sealed class HeroUpgradeOption
    {
        public HeroUpgradeId Id;
        public string Title;
        public string Description;

        public HeroUpgradeOption(HeroUpgradeId id, string title, string description)
        {
            Id = id;
            Title = title;
            Description = description;
        }
    }

    public sealed class HeroProgression : MonoBehaviour
    {
        private sealed class ClassProgress
        {
            public readonly List<HeroUpgradeId> Upgrades = new List<HeroUpgradeId>();
            public int KeenEyeRanks;
            public int Level = 1;
            public int Experience;
            public int PendingChoices;
            public HeroStatModifiers Modifiers = HeroStatModifiers.Default;
        }

        private readonly ClassProgress[] states = { new ClassProgress(), new ClassProgress(), new ClassProgress() };
        private WarriorController warrior;
        private HeroUpgradeOption[] draft;
        private BossRelicSystem relics;

        public int CriticalPercent => Mathf.Min(100, 12 + 5 * State.KeenEyeRanks +
            (relics != null && relics.Has(BossRelicId.TrueSight) ? 8 : 0));
        public const int MaxGold = 99999, BagSize = 3, PotionPrice = 15, VitalityPrice = 55;
        public const int AltarCost = 35, AltarReward = 15;
        public int LastAltarDepth { get; private set; }

        internal string Offer(int depth, Health hp)
        {
            if (depth <= LastAltarDepth) return "sealed";
            if (Gold > MaxGold - AltarReward) return "rich";
            if (!hp.TrySpendHealth(AltarCost)) return "weak";
            LastAltarDepth = depth;
            AwardGold(AltarReward);
            return "offered";
        }

        public const int ForgePrice = 55;
        public int LastForgeDepth { get; private set; }
        internal string Forge(int depth)
        {
            if (depth <= LastForgeDepth) return "spent";
            if (Gold < ForgePrice) return "poor";
            Gold -= ForgePrice;
            LastForgeDepth = depth;
            GrantUpgrade(HeroUpgradeId.Power);
            return "forged";
        }

        public const int CacheReward = 20, ChestReward = 25;
        public int LastTrialDepth { get; private set; }
        public int LastCacheDepth { get; private set; }
        public int LastCampDepth { get; private set; }

        internal void UnlockCache(int depth) => LastTrialDepth = Mathf.Max(LastTrialDepth, depth);

        internal int ClaimCache(int depth)
        {
            if (LastTrialDepth != depth || LastCacheDepth >= depth) return 0;
            LastCacheDepth = depth;
            int previous = Gold;
            AwardGold(CacheReward);
            return Gold - previous;
        }

        internal bool Rest(int depth, Health hp, bool brew)
        {
            if (LastCampDepth >= depth || hp.IsDead) return false;
            if (brew)
            {
                if (Potions >= BagSize) return false;
                Potions++;
            }
            else
            {
                if (hp.Current >= hp.Maximum) return false;
                hp.Heal(hp.Maximum * .30f);
            }
            LastCampDepth = depth;
            return true;
        }

        public int LastChestDepth { get; private set; }
        public int Gold { get; private set; }
        public int Potions { get; private set; }

        internal void AwardGold(int amount) => Gold = Mathf.Min(MaxGold, Gold + amount);

        internal int ClaimChest(int depth)
        {
            if (depth <= LastChestDepth) return 0;
            LastChestDepth = depth;
            int before = Gold;
            AwardGold(ChestReward);
            return Gold - before;
        }

        internal string Trade(bool potion)
        {
            if (potion && Potions >= BagSize) return "full";
            int cost = potion ? PotionPrice : VitalityPrice;
            if (Gold < cost) return "poor";
            Gold -= cost;
            if (potion) Potions++;
            else GrantUpgrade(HeroUpgradeId.Vitality);
            return potion ? "bought" : "vitality";
        }

        internal string Drink(Health hp)
        {
            if (Potions == 0) return "empty";
            if (hp.Current >= hp.Maximum || hp.IsDead) return "healthy";
            Potions--;
            hp.Heal(relics.PotionHealing);
            return "healed";
        }

        public int CurrentLevel => State.Level;
        public int CurrentExperience => State.Experience;
        public int NextLevelExperience => ExperienceForLevel(State.Level);
        public int PendingChoices => State.PendingChoices;
        public float ExperienceRatio => Mathf.Clamp01((float)State.Experience / NextLevelExperience);
        public float KillHealing => State.Modifiers.KillHealing;
        public int MetaRank => warrior == null ? 1 : HeroMetaProgression.Snapshot(warrior.Class).Rank;
        public int RunMetaExperience { get; private set; }
        internal int StartingRank { get; private set; }

        internal void BeginRun()
        {
            RunMetaExperience = 0;
            StartingRank = MetaRank;
            relics.ResetRun();
        }

        public HeroUpgradeOption[] CurrentDraft => draft;
        public BossRelicSystem Relics => relics;
        private ClassProgress State => states[(int)warrior.Class];

        public void Configure(WarriorController owner)
        {
            warrior = owner;
            if (relics == null) relics = new BossRelicSystem(this, warrior);
        }

        public HeroStatModifiers GetModifiers(HeroClass heroClass)
        {
            HeroStatModifiers combined = Combine(states[(int)heroClass].Modifiers, HeroMetaProgression.GetModifiers(heroClass));
            return relics == null ? combined : Combine(combined, relics.GetModifiers(heroClass));
        }

        private static HeroStatModifiers Combine(HeroStatModifiers run, HeroStatModifiers permanent)
        {
            run.DamageMultiplier *= permanent.DamageMultiplier;
            run.MoveMultiplier *= permanent.MoveMultiplier;
            run.AttackDurationMultiplier *= permanent.AttackDurationMultiplier;
            run.DodgeCooldownMultiplier *= permanent.DodgeCooldownMultiplier;
            run.ProjectileSpeedMultiplier *= permanent.ProjectileSpeedMultiplier;
            run.MaximumHealthBonus += permanent.MaximumHealthBonus;
            run.MeleeRadiusBonus += permanent.MeleeRadiusBonus;
            run.RangeBonus += permanent.RangeBonus;
            run.SplashRadiusBonus += permanent.SplashRadiusBonus;
            run.AbilityCooldownMultiplier *= permanent.AbilityCooldownMultiplier;
            run.AbilityCooldownReduction += permanent.AbilityCooldownReduction;
            run.AbilityDamageMultiplier *= permanent.AbilityDamageMultiplier;
            run.AbilityRadiusBonus += permanent.AbilityRadiusBonus;
            run.AbilityProjectileCountBonus += permanent.AbilityProjectileCountBonus;
            run.KillHealing += permanent.KillHealing;
            return run;
        }

        public void AddExperience(int amount)
        {
            if (warrior == null || amount <= 0) return;
            ClassProgress progress = State;
            progress.Experience += amount;
            while (progress.Experience >= ExperienceForLevel(progress.Level))
            {
                progress.Experience -= ExperienceForLevel(progress.Level);
                progress.Level++;
                progress.PendingChoices++;
                Debug.Log($"HERO LEVEL UP: class={warrior.Class} level={progress.Level} pending={progress.PendingChoices}");
            }
            Debug.Log($"HERO XP: class={warrior.Class} xp={progress.Experience}/{ExperienceForLevel(progress.Level)} level={progress.Level} pending={progress.PendingChoices}");
        }

        public void RecordKill(int amount)
        {
            if (warrior == null || amount <= 0) return;
            RunMetaExperience += amount;
            int previousRank = HeroMetaProgression.RecordKill(warrior.Class, amount,
                GameFlow.Instance != null ? GameFlow.Instance.RoomDepth : 1);
            ApplyMetaGrowth(previousRank);
        }

        public void RecordRoomClear(int amount)
        {
            if (warrior == null || amount <= 0) return;
            RunMetaExperience += amount;
            int previousRank = HeroMetaProgression.RecordRoomClear(warrior.Class, amount,
                GameFlow.Instance != null ? GameFlow.Instance.RoomDepth : 1);
            ApplyMetaGrowth(previousRank);
        }

        public void GrantMetaExperienceForQa(int amount)
        {
            if (warrior == null || amount <= 0) return;
            int previousRank = HeroMetaProgression.GrantExperienceForQa(warrior.Class, amount);
            ApplyMetaGrowth(previousRank);
        }

        public void ResetMetaForQa()
        {
            if (warrior == null) return;
            HeroMetaProgression.ResetForQa();
            RunMetaExperience = 0;
            StartingRank = MetaRank;
            warrior.ApplyProgression(GetModifiers(warrior.Class), false, 0f);
        }

        private void ApplyMetaGrowth(int previousRank)
        {
            int currentRank = MetaRank;
            if (currentRank <= previousRank) return;
            float previousMaximum = warrior.MaximumHealth;
            warrior.ApplyProgression(GetModifiers(warrior.Class), false, 0f);
            float healing = Mathf.Max(0f, warrior.MaximumHealth - previousMaximum);
            if (healing > 0f) warrior.GetComponent<Health>().Heal(healing);
            Debug.Log($"META PERKS APPLIED: class={warrior.Class} rank={currentRank} {StatsTel()}");
        }

        internal void SaveProgress(RunSaveData data)
        {
            data.Upgrades.AddRange(State.Upgrades);
            data.MetaXP = RunMetaExperience;
            data.StartingRank = StartingRank;
            data.LastChestDepth = LastChestDepth;
            data.LastForgeDepth = LastForgeDepth;
            data.LastAltarDepth = LastAltarDepth;
            data.LastTrialDepth = LastTrialDepth;
            data.LastCacheDepth = LastCacheDepth;
            data.LastCampDepth = LastCampDepth;
            data.Gold = Gold;
            data.Potions = Potions;
        }

        internal void RestoreProgress(RunSaveData data)
        {
            draft = null;
            State.Level = data.PlayerLevel;
            State.Experience = data.PlayerXP;
            State.PendingChoices = data.PendingChoices;
            RunMetaExperience = Mathf.Max(0, data.MetaXP);
            StartingRank = data.StartingRank > 0 && data.StartingRank <= MetaRank ? data.StartingRank : 0;
            LastChestDepth = data.LastChestDepth;
            LastForgeDepth = data.LastForgeDepth;
            LastAltarDepth = data.LastAltarDepth;
            LastTrialDepth = data.LastTrialDepth;
            LastCacheDepth = data.LastCacheDepth;
            LastCampDepth = data.LastCampDepth;
            Gold = data.Gold;
            Potions = data.Potions;
            State.Upgrades.Clear();
            State.KeenEyeRanks = 0;
            State.Modifiers = HeroStatModifiers.Default;
            foreach (var id in data.Upgrades)
            {
                State.Upgrades.Add(id);
                Apply(ref State.Modifiers, id);
            }
            relics.Restore(data.ActiveRelics);
            warrior.ApplyProgression(GetModifiers(warrior.Class), false, 0f);
        }

        public void PrepareDraft()
        {
            if (State.PendingChoices <= 0) { draft = null; return; }
            if (draft != null && draft.Length == 3) return;
            List<HeroUpgradeOption> pool = AvailableUpgrades(warrior.Class);
            System.Random random = new System.Random(unchecked((int)warrior.Class * 100003 + State.Level * 7919 +
                State.PendingChoices * 131 + (GameFlow.Instance != null ? GameFlow.Instance.RoomDepth : 1)));
            draft = new HeroUpgradeOption[3];
            draft[0] = pool[pool.Count - 1];
            pool.RemoveAt(pool.Count - 1);
            for (int i = 1; i < draft.Length; i++)
            {
                int index = random.Next(pool.Count);
                draft[i] = pool[index];
                pool.RemoveAt(index);
            }
            // Keep the class slot and the original draw stable on checkpoint reload.
            int seed = unchecked(GameFlow.Instance.CombatSeed ^ (State.Level * 73856093) ^
                (State.PendingChoices * 19349663) ^ ((int)warrior.Class * 83492791));
            var rare = new System.Random(seed);
            if (State.KeenEyeRanks < 4 && rare.Next(8) == 0)
                draft[rare.Next(1, 3)] = new HeroUpgradeOption(HeroUpgradeId.KeenEye, "KEEN EYE", "+5% critical chance");
            Debug.Log($"UPGRADE DRAFT: class={warrior.Class} level={State.Level} options={draft[0].Title}|{draft[1].Title}|{draft[2].Title}");
        }

        public HeroUpgradeOption Choose(int index)
        {
            if (State.PendingChoices <= 0 || draft == null || index < 0 || index >= draft.Length) return null;
            ClassProgress progress = State;
            HeroUpgradeOption selected = draft[index];
            progress.PendingChoices--;
            draft = null;
            GrantUpgrade(selected.Id);
            Debug.Log($"UPGRADE CHOSEN: class={warrior.Class} level={progress.Level} upgrade={selected.Title} pending={progress.PendingChoices} {StatsTel()}");
            return selected;
        }

        public void GrantUpgrade(HeroUpgradeId id)
        {
            ClassProgress progress = State;
            progress.Upgrades.Add(id);
            Apply(ref progress.Modifiers, id);
            warrior.ApplyProgression(GetModifiers(warrior.Class), false, id == HeroUpgradeId.Vitality ? 15f : 0f);
            Debug.Log($"UPGRADE APPLIED: class={warrior.Class} upgrade={id} {StatsTel()}");
        }

        private void Apply(ref HeroStatModifiers modifiers, HeroUpgradeId id)
        {
            switch (id)
            {
                case HeroUpgradeId.KeenEye:
                    State.KeenEyeRanks = Mathf.Min(4, State.KeenEyeRanks + 1);
                    break;
                case HeroUpgradeId.Power:
                    modifiers.DamageMultiplier *= 1.18f;
                    break;
                case HeroUpgradeId.Vitality:
                    modifiers.MaximumHealthBonus += 15f;
                    break;
                case HeroUpgradeId.Swiftness:
                    modifiers.MoveMultiplier *= 1.08f;
                    modifiers.DodgeCooldownMultiplier = Mathf.Max(0.55f, modifiers.DodgeCooldownMultiplier * 0.92f);
                    break;
                case HeroUpgradeId.Haste:
                    modifiers.AttackDurationMultiplier = Mathf.Max(0.5f, modifiers.AttackDurationMultiplier * 0.9f);
                    break;
                case HeroUpgradeId.RiftFury:
                    modifiers.DamageMultiplier *= 1.12f;
                    break;
                case HeroUpgradeId.RiftAlacrity:
                    modifiers.AbilityCooldownMultiplier = Mathf.Max(0.5f, modifiers.AbilityCooldownMultiplier * 0.88f);
                    break;
                case HeroUpgradeId.RiftSiphon:
                    modifiers.KillHealing += 3f;
                    break;
                case HeroUpgradeId.AbilityMastery:
                    if (warrior.Class == HeroClass.Warrior)
                    {
                        modifiers.AbilityRadiusBonus += 0.35f;
                        modifiers.AbilityCooldownReduction += 0.5f;
                    }
                    else if (warrior.Class == HeroClass.Archer)
                    {
                        modifiers.AbilityProjectileCountBonus += 2;
                        modifiers.AbilityCooldownReduction += 0.4f;
                    }
                    else
                    {
                        modifiers.AbilityDamageMultiplier *= 1.25f;
                        modifiers.AbilityCooldownReduction += 0.6f;
                    }
                    break;
                case HeroUpgradeId.ClassSpecial:
                    if (warrior.Class == HeroClass.Warrior) modifiers.MeleeRadiusBonus += 0.2f;
                    else if (warrior.Class == HeroClass.Archer)
                    {
                        modifiers.ProjectileSpeedMultiplier *= 1.2f;
                        modifiers.RangeBonus += 2f;
                    }
                    else modifiers.SplashRadiusBonus += 0.45f;
                    break;
            }
        }

        private static List<HeroUpgradeOption> AvailableUpgrades(HeroClass heroClass)
        {
            string power = heroClass == HeroClass.Warrior ? "TEMPERED BLADE" : heroClass == HeroClass.Archer ? "DEADLY DRAW" : "ARCANE FORCE";
            string specialTitle = heroClass == HeroClass.Warrior ? "WIDE ARC" : heroClass == HeroClass.Archer ? "SWIFT ARROWS" : "EXPANDING VOID";
            string specialDescription = heroClass == HeroClass.Warrior ? "+0.20 m sword strike radius" :
                heroClass == HeroClass.Archer ? "+20% arrow speed  -  +2 m range" : "+0.45 m arcane blast radius";
            string masteryTitle = heroClass == HeroClass.Warrior ? "CYCLONE MASTERY" :
                heroClass == HeroClass.Archer ? "VOLLEY MASTERY" : "NOVA MASTERY";
            string masteryDescription = heroClass == HeroClass.Warrior ? "+0.35 m radius  -  0.5 s faster cooldown" :
                heroClass == HeroClass.Archer ? "+2 arrows  -  0.4 s faster cooldown" : "+25% nova damage  -  0.6 s faster cooldown";
            return new List<HeroUpgradeOption>
            {
                new HeroUpgradeOption(HeroUpgradeId.Power, power, "+18% attack damage"),
                new HeroUpgradeOption(HeroUpgradeId.Vitality, "RIFT VITALITY", "+15 maximum HP  -  heal 15 HP"),
                new HeroUpgradeOption(HeroUpgradeId.Swiftness, "RIFT BOOTS", "+8% move speed  -  faster dodge recovery"),
                new HeroUpgradeOption(HeroUpgradeId.Haste, "BATTLE RHYTHM", "10% faster attack recovery"),
                new HeroUpgradeOption(HeroUpgradeId.RiftFury, "RIFT FURY", "+12% basic and ability damage"),
                new HeroUpgradeOption(HeroUpgradeId.RiftAlacrity, "RIFT ALACRITY", "12% shorter active ability cooldown"),
                new HeroUpgradeOption(HeroUpgradeId.RiftSiphon, "RIFT SIPHON", "Heal 3 HP per enemy kill"),
                new HeroUpgradeOption(HeroUpgradeId.AbilityMastery, masteryTitle, masteryDescription),
                new HeroUpgradeOption(HeroUpgradeId.ClassSpecial, specialTitle, specialDescription)
            };
        }

        private static int ExperienceForLevel(int level) => Mathf.Max(5, Mathf.RoundToInt(60f * Mathf.Pow(1.3f, level - 1) / 5f) * 5);

        private string StatsTel() =>
            $"damage={warrior.AttackDamage:0.0} max_hp={warrior.MaximumHealth:0} move={warrior.MoveSpeed:0.00} recovery={warrior.AttackDuration:0.00} melee={warrior.MeleeRadius:0.00} range={warrior.AttackRange:0.00} projectile={warrior.ProjectileSpeed:0.00} splash={warrior.SplashRadius:0.00} ability_cd={warrior.AbilityCooldownDuration:0.00} ability_damage={warrior.AbilityDamage:0.0} ability_radius={warrior.AbilityRadius:0.00} ability_projectiles={warrior.AbilityProjectileCount} kill_heal={KillHealing:0} crit_pct={CriticalPercent} gold={Gold} potions={Potions}";

        public string QaTel()
        {
            if (warrior == null) return "progression=unconfigured";
            string options = draft == null ? "None" : string.Join("|", Array.ConvertAll(draft, option => option.Title));
            return $"level={State.Level} xp={State.Experience}/{NextLevelExperience} pending={State.PendingChoices} options={options} {StatsTel()} {HeroMetaProgression.QaTel(warrior.Class)} {(relics == null ? "relics=unconfigured" : relics.QaTel())}";
        }
    }
}
