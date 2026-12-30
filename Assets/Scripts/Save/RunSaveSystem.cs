using System;
using System.IO;
using UnityEngine;

namespace CubeRift
{
    /// <summary>
    /// Atomic save/reload of the active run. Lives alongside -qaOut isolation:
    /// QA runs never touch the real player profile. The previous checkpoint lives
    /// in .bak. A version mismatch or inaccessible file disables persistence.
    /// </summary>
    public static class RunSaveSystem
    {
        private const int Version = 2;
        private static string savePath;
        private static bool qaIsolated;
        private static SaveFile storage;
        private static SaveFile Storage => storage ??= new SaveFile(CurrentSavePath,
            message => Debug.LogWarning("RUN SAVE " + message));

        public static string CurrentSavePath
        {
            get
            {
                EnsurePath();
                return savePath;
            }
        }

        public static bool IsQaIsolated
        {
            get
            {
                EnsurePath();
                return qaIsolated;
            }
        }

        private static bool Valid(RunSaveData d)
        {
            if (d == null || d.Version != Version || d.Depth < 1 || d.LocationDepth < 1 ||
                d.RoomsInLocation < 4 || d.RoomsInLocation > 8 || d.RoomInLocation < 1 ||
                d.RoomInLocation > d.RoomsInLocation || d.PlayerLevel < 1 || d.PlayerXP < 0 ||
                d.LastTrialDepth < 0 || d.LastTrialDepth > d.Depth ||
                d.LastCacheDepth < 0 || d.LastCacheDepth > d.LastTrialDepth ||
                d.LastCampDepth < 0 || d.LastCampDepth > d.Depth ||
                d.LastAltarDepth < 0 || d.LastAltarDepth > d.Depth ||
                d.LastForgeDepth < 0 || d.LastForgeDepth > d.Depth ||
                d.LastChestDepth < 0 || d.LastChestDepth > d.Depth || d.Gold < 0 || d.Gold > HeroProgression.MaxGold || d.Potions < 0 || d.Potions > HeroProgression.BagSize ||
                d.PendingChoices < 0 || d.PendingChoices >= d.PlayerLevel ||
                (d.Stage == GameState.Upgrade) != (d.PendingChoices > 0) ||
                !(d.PlayerHP > 0 && d.PlayerHP <= d.PlayerMaxHP && d.PlayerMaxHP < float.PositiveInfinity) ||
                d.SecondaryVariant < 0 || d.SecondaryVariant > 1 ||
                !Enum.IsDefined(typeof(HeroClass), d.Hero) ||
                !Enum.IsDefined(typeof(RoomRouteType), d.CurrentRoute) ||
                d.PlanVersion < 0 || d.PlanVersion > 1 ||
                (d.PlanVersion == 1 && (!Enum.IsDefined(typeof(ArenaTemplateKind),d.ArenaId) ||
                    !Enum.IsDefined(typeof(SquadKind),d.SquadId))) ||
                (d.Dimension != "OVERWORLD" && d.Dimension != "NETHER" && d.Dimension != "END") ||
                string.IsNullOrEmpty(d.CurrentMapNode) || d.VisitedMapNodes == null ||
                d.Upgrades == null || d.ActiveRelics == null || d.ActiveRelics.Count > BossRelicSystem.MaxActiveRelics)
                return false;
            if (d.HasRecord)
            {
                if (d.Kills < 0 || d.Bosses < 0 || d.Bosses > d.Kills || d.Strikes < 0 ||
                    d.ClearedRisks < 0 || d.ClearedRisks > d.Depth ||
                    d.RiftCharge < 0 || d.RiftCharge > 5 || d.RiftCharge > d.ClearedRisks ||
                    !(d.BestCritical >= 0f && d.BestCritical < float.PositiveInfinity) ||
                    d.FoundRelics == null || d.FoundRelics.Count > BossRelicCatalog.AllIds.Count) return false;
                foreach (string id in d.FoundRelics)
                    if (string.IsNullOrEmpty(id) || !Enum.IsDefined(typeof(BossRelicId), id)) return false;
                if (d.RiskDepth != 0 &&
                    !(d.RoomInLocation + 1 < d.RoomsInLocation && d.Stage == GameState.RiftOpen && d.RiskDepth == d.Depth+1) &&
                    !(d.RoomInLocation >= 2 && d.RoomInLocation < d.RoomsInLocation &&
                      d.Stage == GameState.Playing && d.RiskDepth == d.Depth)) return false;
            }
            foreach (var id in d.Upgrades)
                if (!Enum.IsDefined(typeof(HeroUpgradeId), id)) return false;
            var equipped = new System.Collections.Generic.HashSet<string>();
            foreach (var id in d.ActiveRelics)
                if (string.IsNullOrEmpty(id) || !Enum.IsDefined(typeof(BossRelicId), id) || !equipped.Add(id)) return false;
            if (d.OfferedRelics != null && d.OfferedRelics.Count != 0)
            {
                if (d.Stage != GameState.RelicDraft || d.OfferedRelics.Count != BossRelicSystem.DraftSize) return false;
                foreach (string id in d.OfferedRelics)
                    if (string.IsNullOrEmpty(id) || !Enum.IsDefined(typeof(BossRelicId), id) || !equipped.Add(id)) return false;
            }
            return d.Stage == GameState.Playing || d.Stage == GameState.Upgrade ||
                d.Stage == GameState.RelicDraft || d.Stage == GameState.Map ||
                d.Stage == GameState.RouteChoice || d.Stage == GameState.RiftOpen;
        }

        public static bool SaveExists()
        {
            EnsurePath();
            return File.Exists(savePath) || File.Exists(savePath + ".bak");
        }

        /// <summary>Save the current run state. Called at checkpoints.</summary>
        public static void SaveRun(RunSaveData data)
        {
            if (data == null || !Storage.CanWrite) return;
            if (!Valid(data))
            {
                Debug.LogWarning("RUN SAVE skipped invalid checkpoint");
                return;
            }
            try
            {
                Storage.Write(JsonUtility.ToJson(data, true));
                Debug.Log($"RUN SAVE: path={savePath} depth={data.Depth} location={data.LocationDepth} room={data.RoomInLocation} qa_isolated={qaIsolated}");
            }
            catch (Exception exception)
            {
                Debug.LogError($"RUN SAVE ERROR: path={savePath} error={exception.Message}");
            }
        }

        private static RunSaveData Decode(string json)
        {
            var data = new RunSaveData { Version = int.MinValue };
            JsonUtility.FromJsonOverwrite(json, data);
            if (data.Version != int.MinValue && data.Version != Version)
                throw new NotSupportedException($"Unsupported run version {data.Version}");
            return Valid(data) ? data : null;
        }

        /// <summary>Load the checkpoint, recovering its predecessor if missing or damaged.</summary>
        public static RunSaveData LoadRun()
        {
            RunSaveData data = Storage.Load(Decode);
            if (data != null)
                Debug.Log($"RUN LOAD: path={savePath} depth={data.Depth} location={data.LocationDepth} room={data.RoomInLocation} qa_isolated={qaIsolated}");
            return data;
        }

        /// <summary>Forget both generations when the player starts over or is defeated.</summary>
        public static void DeleteRun()
        {
            if (!Storage.CanWrite) return;
            try
            {
                Storage.Delete();
                Debug.Log($"RUN SAVE DELETED: path={savePath}");
            }
            catch (Exception exception)
            {
                Debug.LogWarning("RUN SAVE DELETE FAILED: " + exception.Message);
            }
        }

        private static void EnsurePath()
        {
            if (!string.IsNullOrEmpty(savePath)) return;

            string[] arguments = Environment.GetCommandLineArgs();
            string output = ArgumentValue(arguments, "-qaOut");
            if (!string.IsNullOrWhiteSpace(output))
            {
                qaIsolated = true;
                savePath = Path.Combine(Path.GetFullPath(output), "run-save.json");
                return;
            }

            bool qa = HasArgument(arguments, "-qaSteps") || HasArgument(arguments, "-qaStepsFile");
            if (qa)
            {
                qaIsolated = true;
                savePath = Path.Combine(Directory.GetCurrentDirectory(), "QA",
                    "run-save-" + Guid.NewGuid().ToString("N") + ".json");
                return;
            }

            qaIsolated = false;
            savePath = Path.Combine(Application.persistentDataPath, "run-save.json");
        }

        private static string ArgumentValue(string[] arguments, string name)
        {
            for (int i = 0; i < arguments.Length - 1; i++)
                if (string.Equals(arguments[i], name, StringComparison.OrdinalIgnoreCase)) return arguments[i + 1];
            return null;
        }

        private static bool HasArgument(string[] arguments, string name)
        {
            foreach (string argument in arguments)
                if (string.Equals(argument, name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }
}
