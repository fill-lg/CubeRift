using System;
using System.Collections.Generic;
using UnityEngine;

namespace CubeRift
{
    /// <summary>
    /// Run-local boss relics. A new
    /// HeroProgression (scene restart) or ResetRun starts with an empty loadout.
    /// </summary>
    public sealed partial class BossRelicSystem
    {
        public const int DraftSize = 3;
        public const int MaxActiveRelics = 2;

        private readonly HeroProgression progression;
        private readonly WarriorController warrior;
        private readonly List<BossRelicId> activeRelics = new List<BossRelicId>(MaxActiveRelics);
        private readonly HashSet<int> draftedBossDepths = new HashSet<int>();
        private BossRelicOption[] draft;
        private HeroClass relicClass;
        private int draftBossDepth = -1;

        public event Action<BossRelicOption[]> Drafted;
        public event Action<BossRelicOption, BossRelicOption> Chosen;
        public event Action<BossRelicOption, BossRelicOption> Applied;
        public event Action RunReset;

        public bool HasDraft => CurrentDraft != null;
        public int CurrentBossDepth => CurrentDraft == null ? -1 : draftBossDepth;

        public BossRelicOption[] CurrentDraft
        {
            get
            {
                SynchronizeClass(warrior.Class);
                return draft;
            }
        }

        public BossRelicOption[] ActiveRelics
        {
            get
            {
                SynchronizeClass(warrior.Class);
                BossRelicOption[] result = new BossRelicOption[activeRelics.Count];
                for (int i = 0; i < activeRelics.Count; i++)
                    result[i] = BossRelicCatalog.CreateOption(activeRelics[i], relicClass);
                return result;
            }
        }

        /// <summary>
        /// The relic that any choice from the current draft will replace.
        /// Replacement is FIFO: the earliest acquired active relic leaves first.
        /// </summary>
        public BossRelicOption PendingReplacement
        {
            get
            {
                if (CurrentDraft == null || activeRelics.Count < MaxActiveRelics) return null;
                return BossRelicCatalog.CreateOption(activeRelics[0], relicClass);
            }
        }

        internal BossRelicSystem(HeroProgression owner, WarriorController ownerWarrior)
        {
            progression = owner;
            warrior = ownerWarrior;
            relicClass = warrior.Class;
        }

        /// <summary>
        /// Creates one deterministic draft for a defeated boss. Call only after all
        /// normal upgrade drafts for that boss have been resolved. Repeated calls for
        /// the same boss depth cannot generate another reward.
        /// </summary>
        public bool PrepareDraft(int bossRoomDepth, int roomSeed = 0, RunSaveData savedDraft = null)
        {
            SynchronizeClass(warrior.Class);
            if (bossRoomDepth <= 0)
            {
                Debug.LogWarning($"RELIC DRAFT REJECTED: invalid boss_depth={bossRoomDepth}");
                return false;
            }
            if (draft != null) return draftBossDepth == bossRoomDepth;
            if (draftedBossDepths.Contains(bossRoomDepth)) return false;
            if (progression.PendingChoices > 0 || progression.CurrentDraft != null)
            {
                Debug.Log($"RELIC DRAFT DEFERRED: class={relicClass} boss_depth={bossRoomDepth} upgrade_pending={progression.PendingChoices}");
                return false;
            }

            int seed = unchecked(0x52454C49 + ((int)relicClass + 1) * 100003 + bossRoomDepth * 7919);
            draft = new BossRelicOption[DraftSize];
            if (savedDraft?.OfferedRelics != null && savedDraft.OfferedRelics.Count == DraftSize)
            {
                for (int i=0; i<DraftSize; ++i)
                    draft[i] = BossRelicCatalog.CreateOption((BossRelicId)Enum.Parse(typeof(BossRelicId),
                        savedDraft.OfferedRelics[i]),relicClass);
            }
            else
            {
                bool oldOffer = savedDraft != null;
                var pool = Roll(seed,roomSeed,activeRelics,oldOffer);
                for (int i=0; i<DraftSize; ++i) draft[i] = BossRelicCatalog.CreateOption(pool[i],relicClass);
            }
            draftBossDepth = bossRoomDepth;
            draftedBossDepths.Add(bossRoomDepth);

            Debug.Log($"RELIC DRAFT: class={relicClass} boss_depth={bossRoomDepth} options={OptionIds(draft)} replacement={ReplacementId()}");
            Drafted?.Invoke((BossRelicOption[])draft.Clone());
            return true;
        }

        internal static List<BossRelicId> Roll(int seed, int roomSeed, List<BossRelicId> equipped, bool oldOffer)
        {
            int count = oldOffer ? BossRelicCatalog.OriginalCount : BossRelicCatalog.AllIds.Count;
            var pool = new List<BossRelicId>(count);
            for (int i=0; i<count; ++i)
            {
                BossRelicId id = BossRelicCatalog.AllIds[i];
                if (!equipped.Contains(id)) pool.Add(id);
            }
            var random = new System.Random(oldOffer ? seed : seed ^ roomSeed);
            if (oldOffer)
            {
                // Keep the exact pre-expansion card order for a paused v2 choice.
                for (int i=pool.Count-1; i>0; --i)
                {
                    int j = random.Next(i+1);
                    (pool[i],pool[j]) = (pool[j],pool[i]);
                }
                return pool;
            }
            // Sample without replacement. Pick the guaranteed rare-or-better card
            // first, then move it to a random slot so it cannot bias the first key.
            for (int i=0; i<DraftSize; ++i)
            {
                int Weight(BossRelicId id) => i==0 && BossRelicCatalog.Rarity(id)<RelicRarity.Rare
                    ? 0 : BossRelicCatalog.Weight(id);
                int total = 0;
                for (int j=i;j<pool.Count;j++) total += Weight(pool[j]);
                int ticket = random.Next(total);
                for (int j=i;j<pool.Count;j++)
                {
                    ticket -= Weight(pool[j]);
                    if (ticket>=0) continue;
                    (pool[i],pool[j]) = (pool[j],pool[i]);
                    break;
                }
            }
            int slot = random.Next(DraftSize);
            (pool[0],pool[slot]) = (pool[slot],pool[0]);
            return pool;
        }

        public BossRelicOption Choose(int index)
        {
            SynchronizeClass(warrior.Class);
            if (draft == null || index < 0 || index >= draft.Length) return null;

            BossRelicOption selected = draft[index];
            if (activeRelics.Contains(selected.Id)) return null;
            BossRelicOption replaced = PendingReplacement;
            if (activeRelics.Count >= MaxActiveRelics) activeRelics.RemoveAt(0);
            activeRelics.Add(selected.Id);
            ResetEncounter();
            draft = null;
            draftBossDepth = -1;

            Debug.Log($"RELIC CHOSEN: class={relicClass} relic={selected.Id} replaced={replaced?.Id.ToString() ?? "None"} active={ActiveIds()}");
            Chosen?.Invoke(selected, replaced);
            ApplySelection(selected, replaced);
            return selected;
        }

        /// <summary>Clears relics and boss-draft history, then immediately reapplies stats.</summary>
        public void ResetRun()
        {
            ClearState(warrior.Class);
            warrior.ApplyProgression(progression.GetModifiers(warrior.Class), false, 0f);
            Debug.Log($"RELIC RESET: class={relicClass} reason=new_run");
            RunReset?.Invoke();
        }

        internal void Restore(List<string> ids)
        {
            ClearState(warrior.Class);
            foreach (var id in ids)
                activeRelics.Add((BossRelicId)Enum.Parse(typeof(BossRelicId), id));
        }

        public HeroStatModifiers GetModifiers(HeroClass heroClass)
        {
            if (heroClass == warrior.Class) SynchronizeClass(heroClass);
            return heroClass == relicClass
                ? BossRelicCatalog.BuildModifiers(activeRelics, heroClass)
                : HeroStatModifiers.Default;
        }

        public string QaTel()
        {
            SynchronizeClass(warrior.Class);
            string options = draft == null ? "None" : OptionIds(draft);
            return $"relic_class={relicClass} relic_draft_boss={draftBossDepth} relic_options={options} " +
                $"relic_active={ActiveIds()} relic_replace={ReplacementId()} relic_boss_drafts={draftedBossDepths.Count} echo_ready={(EchoReady ? 1 : 0)}";
        }

        private void ApplySelection(BossRelicOption selected, BossRelicOption replaced)
        {
            float previousMaximum = warrior.MaximumHealth;
            warrior.ApplyProgression(progression.GetModifiers(warrior.Class), false, 0f);
            float maximumGained = Mathf.Max(0f, warrior.MaximumHealth - previousMaximum);
            if (selected.Id == BossRelicId.WardenHeart && maximumGained > 0f)
                warrior.GetComponent<Health>().Heal(maximumGained);

            Health health = warrior.GetComponent<Health>();
            Debug.Log($"RELIC APPLIED: class={relicClass} relic={selected.Id} replaced={replaced?.Id.ToString() ?? "None"} " +
                $"active={ActiveIds()} damage={warrior.AttackDamage:0.0} max_hp={warrior.MaximumHealth:0.0} " +
                $"hp={health.Current:0.0} move={warrior.MoveSpeed:0.00} ability_damage={warrior.AbilityDamage:0.0} " +
                $"ability_radius={warrior.AbilityRadius:0.00} ability_projectiles={warrior.AbilityProjectileCount}");
            Applied?.Invoke(selected, replaced);
        }

        private void SynchronizeClass(HeroClass nextClass)
        {
            if (nextClass == relicClass) return;
            ClearState(nextClass);
            Debug.Log($"RELIC RESET: class={relicClass} reason=class_change");
            RunReset?.Invoke();
        }

        private void ClearState(HeroClass nextClass)
        {
            ResetEncounter();
            activeRelics.Clear();
            draftedBossDepths.Clear();
            draft = null;
            draftBossDepth = -1;
            relicClass = nextClass;
        }

        private string ActiveIds()
        {
            if (activeRelics.Count == 0) return "None";
            string[] ids = new string[activeRelics.Count];
            for (int i = 0; i < activeRelics.Count; i++) ids[i] = activeRelics[i].ToString();
            return string.Join("|", ids);
        }

        private string ReplacementId() => draft == null || activeRelics.Count < MaxActiveRelics
            ? "None"
            : activeRelics[0].ToString();

        private static string OptionIds(BossRelicOption[] options) =>
            string.Join("|", Array.ConvertAll(options, option => option.Id.ToString()));
    }
}
