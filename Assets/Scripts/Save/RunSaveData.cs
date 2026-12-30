using System;
using System.Collections.Generic;
using UnityEngine;

namespace CubeRift
{
    /// <summary>
    /// Serializable snapshot of an active run. Saved atomically at room boundaries and reward choices,
    /// independent of the persistent meta-progression profile.
    /// </summary>
    [Serializable]
    public sealed class RunSaveData
    {
        public int Version = 2;
        public HeroClass Hero;
        public GameState Stage;
        public float Elapsed;
        public int MetaXP;
        public string RunId;
        public int StartingRank; // Zero in older v2 saves. The report then shows only the known rank.
        public bool HasRecord, IncompleteHistory;
        public int Kills, Bosses, Strikes, ClearedRisks, RiskDepth;
        public int RiftCharge; // Old v2 checkpoints start at zero.
        public float BestCritical;
        public List<string> FoundRelics = new List<string>();
        public int Gold;
        public int Potions;
        public int LastChestDepth, LastForgeDepth, LastAltarDepth;
        public int LastTrialDepth, LastCacheDepth, LastCampDepth;
        public bool Sanctuary;
        public int MapSeed;
        public string NextNode;
        public List<HeroUpgradeId> Upgrades = new List<HeroUpgradeId>();
        public int Depth;
        public int LocationDepth;
        public int RoomInLocation;
        public int RoomsInLocation;
        public int RunSeed;
        // A missing revision means the old shared random sequence, for the rest of that run.
        public int PlanVersion;
        public int ArenaId, SquadId;
        public string Dimension = "OVERWORLD";
        public float PlayerHP;
        public float PlayerMaxHP;
        public int PlayerLevel;
        public int PlayerXP;
        public int PendingChoices;
        public int SecondaryVariant;
        public List<string> ActiveRelics = new List<string>();
        // An older v2 draft has no saved cards. Reconstruct it with its original six-item pool.
        public List<string> OfferedRelics = new List<string>();
        public List<string> VisitedMapNodes = new List<string>();
        public string CurrentMapNode;
        public int CurrentRoute = 0; // (int)RoomRouteType
    }
}
