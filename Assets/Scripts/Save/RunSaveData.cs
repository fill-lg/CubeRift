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
        public bool Sanctuary;
        public int MapSeed;
        public string NextNode;
        public List<HeroUpgradeId> Upgrades = new List<HeroUpgradeId>();
        public int Depth;
        public int LocationDepth;
        public int RoomInLocation;
        public int RoomsInLocation;
        public int RunSeed;
        public string Dimension = "OVERWORLD";
        public float PlayerHP;
        public float PlayerMaxHP;
        public int PlayerLevel;
        public int PlayerXP;
        public int PendingChoices;
        public int SecondaryVariant;
        public List<string> ActiveRelics = new List<string>();
        public List<string> VisitedMapNodes = new List<string>();
        public string CurrentMapNode;
        public int CurrentRoute = 0; // (int)RoomRouteType
    }
}
