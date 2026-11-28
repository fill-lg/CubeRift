using System;
using System.Collections.Generic;
using UnityEngine;

namespace CubeRift
{
    public enum HeroUpgradeId { Power, Vitality, Swiftness, Haste, ClassSpecial }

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

        public static HeroStatModifiers Default => new HeroStatModifiers
        {
            DamageMultiplier = 1f,
            MoveMultiplier = 1f,
            AttackDurationMultiplier = 1f,
            DodgeCooldownMultiplier = 1f,
            ProjectileSpeedMultiplier = 1f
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
            public int Level = 1;
            public int Experience;
            public int PendingChoices;
            public HeroStatModifiers Modifiers = HeroStatModifiers.Default;
        }

        private readonly ClassProgress[] states = { new ClassProgress(), new ClassProgress(), new ClassProgress() };
        private WarriorController warrior;
        private HeroUpgradeOption[] draft;

        public int CurrentLevel => State.Level;
        public int CurrentExperience => State.Experience;
        public int NextLevelExperience => ExperienceForLevel(State.Level);
        public int PendingChoices => State.PendingChoices;
        public float ExperienceRatio => Mathf.Clamp01((float)State.Experience / NextLevelExperience);
        public HeroUpgradeOption[] CurrentDraft => draft;
        private ClassProgress State => states[(int)warrior.Class];

        public void Configure(WarriorController owner)
        {
            warrior = owner;
        }

        public HeroStatModifiers GetModifiers(HeroClass heroClass) => states[(int)heroClass].Modifiers;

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
            Debug.Log($"UPGRADE DRAFT: class={warrior.Class} level={State.Level} options={draft[0].Title}|{draft[1].Title}|{draft[2].Title}");
        }

        public HeroUpgradeOption Choose(int index)
        {
            if (State.PendingChoices <= 0 || draft == null || index < 0 || index >= draft.Length) return null;
            ClassProgress progress = State;
            HeroUpgradeOption selected = draft[index];
            Apply(ref progress.Modifiers, selected.Id);
            progress.PendingChoices--;
            draft = null;
            warrior.ApplyProgression(GetModifiers(warrior.Class), false, selected.Id == HeroUpgradeId.Vitality ? 15f : 0f);
            Debug.Log($"UPGRADE CHOSEN: class={warrior.Class} level={progress.Level} upgrade={selected.Title} pending={progress.PendingChoices} {StatsTel()}");
            return selected;
        }

        private void Apply(ref HeroStatModifiers modifiers, HeroUpgradeId id)
        {
            switch (id)
            {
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
            return new List<HeroUpgradeOption>
            {
                new HeroUpgradeOption(HeroUpgradeId.Power, power, "+18% attack damage"),
                new HeroUpgradeOption(HeroUpgradeId.Vitality, "RIFT VITALITY", "+15 maximum HP  -  heal 15 HP"),
                new HeroUpgradeOption(HeroUpgradeId.Swiftness, "RIFT BOOTS", "+8% move speed  -  faster dodge recovery"),
                new HeroUpgradeOption(HeroUpgradeId.Haste, "BATTLE RHYTHM", "10% faster attack recovery"),
                new HeroUpgradeOption(HeroUpgradeId.ClassSpecial, specialTitle, specialDescription)
            };
        }

        private static int ExperienceForLevel(int level) => Mathf.Max(5, Mathf.RoundToInt(60f * Mathf.Pow(1.3f, level - 1) / 5f) * 5);

        private string StatsTel() =>
            $"damage={warrior.AttackDamage:0.0} max_hp={warrior.MaximumHealth:0} move={warrior.MoveSpeed:0.00} recovery={warrior.AttackDuration:0.00} melee={warrior.MeleeRadius:0.00} splash={warrior.SplashRadius:0.00}";

        public string QaTel()
        {
            if (warrior == null) return "progression=unconfigured";
            string options = draft == null ? "None" : string.Join("|", Array.ConvertAll(draft, option => option.Title));
            return $"level={State.Level} xp={State.Experience}/{NextLevelExperience} pending={State.PendingChoices} options={options} {StatsTel()}";
        }
    }
}
