using System;
using System.Collections.Generic;
using UnityEngine;

namespace CubeRift
{
    // Statistics follow the same checkpoint boundary as HP, loot and XP.
    internal sealed class RunRecord
    {
        // The depth locks the contract to a room. Charge changes once at the room boundary.
        internal const int RiskDamagePercent = 25;
        internal const int MaxCharge = 5;
        internal int Charge { get; private set; }
        internal int NextRisk => Math.Min(Charge + 1, MaxCharge);
        internal int SafeCharge => Math.Max(0, Charge - 1);
        internal int RiskGold => NextRisk switch { 1 => 15, 2 => 20, 3 => 25, 4 => 30, _ => 40 };
        internal bool IncompleteHistory { get; private set; }
        internal int Kills { get; private set; }
        internal int Bosses { get; private set; }
        internal string RunId { get; private set; } = Guid.NewGuid().ToString("N");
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

        internal void EnterOrdinaryRoom()
        {
            if (RiskDepth == 0) Charge = SafeCharge;
        }

        internal bool FinishRisk(int depth)
        {
            if (RiskDepth == 0 || depth != RiskDepth) return false;
            RiskDepth = 0;
            Charge = NextRisk;
            RisksCleared++;
            return true;
        }

        internal void SaveTo(RunSaveData data, int segmentStrikes)
        {
            data.HasRecord = true;
            data.RunId = RunId;
            data.IncompleteHistory = IncompleteHistory;
            data.Kills = Kills;
            data.Bosses = Bosses;
            data.ClearedRisks = RisksCleared;
            data.RiskDepth = RiskDepth;
            data.RiftCharge = Charge;
            data.Strikes = EarlierStrikes + segmentStrikes;
            data.BestCritical = BestCritical;
            foreach (var id in BossRelicCatalog.AllIds)
                if (relics.Contains(id)) data.FoundRelics.Add(id.ToString());
        }

        internal void RestoreFrom(RunSaveData data)
        {
            // Stable even if an old checkpoint is reloaded before the next autosave.
            RunId = string.IsNullOrEmpty(data.RunId) ? $"legacy-{(int)data.Hero}-{data.RunSeed}" : data.RunId;
            relics.Clear();
            IncompleteHistory = !data.HasRecord || data.IncompleteHistory;
            if (data.HasRecord)
            {
                Kills = data.Kills;
                Bosses = data.Bosses;
                EarlierStrikes = data.Strikes;
                RisksCleared = data.ClearedRisks;
                RiskDepth = data.RiskDepth;
                Charge = data.RiftCharge;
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
