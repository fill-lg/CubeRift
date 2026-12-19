using System;
using System.Collections.Generic;
using UnityEngine;

namespace CubeRift
{
    // Statistics follow the same checkpoint boundary as HP, loot and XP.
    internal sealed class RunRecord
    {
        internal const int RiskGold = 15, RiskDamagePercent = 25;
        internal bool IncompleteHistory { get; private set; }
        internal int Kills { get; private set; }
        internal int Bosses { get; private set; }
        internal int RisksCleared { get; private set; }
        internal int RiskDepth { get; private set; }
        internal float BestCritical { get; private set; }
        internal int EarlierStrikes { get; private set; }
        private readonly HashSet<BossRelicId> relics = new HashSet<BossRelicId>();
        internal bool Found(BossRelicId id) => relics.Contains(id);
        internal int RelicCount => relics.Count;
        internal void Discover(BossRelicId id) => relics.Add(id);

        internal void CountKill(bool boss)
        {
            Kills++;
            if (boss) Bosses++;
        }

        internal void RecordHit(Health target, float lost, float absorbed, bool critical, bool boss)
        {
            // Use the effective HP loss of a single hit. Shield damage and overkill are excluded.
            if (critical) BestCritical = Mathf.Max(BestCritical, lost);
        }

        internal void ToggleRisk(int nextDepth)
        {
            RiskDepth = RiskDepth == nextDepth ? 0 : nextDepth;
        }

        internal bool FinishRisk(int depth)
        {
            if (RiskDepth == 0 || depth != RiskDepth) return false;
            RiskDepth = 0;
            RisksCleared++;
            return true;
        }

        internal void SaveTo(RunSaveData data, int segmentStrikes)
        {
            data.HasRecord = true;
            data.IncompleteHistory = IncompleteHistory;
            data.Kills = Kills;
            data.Bosses = Bosses;
            data.ClearedRisks = RisksCleared;
            data.RiskDepth = RiskDepth;
            data.Strikes = EarlierStrikes + segmentStrikes;
            data.BestCritical = BestCritical;
            foreach (var id in BossRelicCatalog.AllIds)
                if (relics.Contains(id)) data.FoundRelics.Add(id.ToString());
        }

        internal void RestoreFrom(RunSaveData data)
        {
            relics.Clear();
            IncompleteHistory = !data.HasRecord || data.IncompleteHistory;
            if (data.HasRecord)
            {
                Kills = data.Kills;
                Bosses = data.Bosses;
                EarlierStrikes = data.Strikes;
                RisksCleared = data.ClearedRisks;
                RiskDepth = data.RiskDepth;
                BestCritical = data.BestCritical;
                foreach (string id in data.FoundRelics) relics.Add((BossRelicId)Enum.Parse(typeof(BossRelicId),id));
            }
            else
            {
                // Older v2 runs only identify completed worlds and currently equipped relics.
                Bosses = data.LocationDepth - 1;
                if (data.RoomInLocation == data.RoomsInLocation && data.Stage != GameState.Playing) Bosses++;
                Kills = Bosses;
            }
            foreach (string id in data.ActiveRelics) relics.Add((BossRelicId)Enum.Parse(typeof(BossRelicId),id));
        }
    }
}
