using System.Globalization;
using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace CubeRift
{
    /// <summary>
    /// Atomic save/reload of the active run. Lives alongside -qaOut isolation:
    /// QA runs never touch the real player profile. Invalid JSON is backed up as
    /// .bak and replaced with defaults.
    /// </summary>
    public static class RunSaveSystem
    {
        private const int Version = 1;
        private static string savePath;
        private static bool qaIsolated;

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

        public static bool SaveExists()
        {
            EnsurePath();
            return File.Exists(savePath);
        }

        /// <summary>Save the current run state. Called after every reward.</summary>
        public static void SaveRun(RunSaveData data)
        {
            if (data == null) return;
            EnsurePath();
            string temporary = savePath + ".tmp";
            try
            {
                string directory = Path.GetDirectoryName(savePath);
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
                File.WriteAllText(temporary, JsonUtility.ToJson(data, true), new UTF8Encoding(false));

                if (File.Exists(savePath))
                {
                    try { File.Replace(temporary, savePath, null); }
                    catch (IOException) { File.Delete(savePath); File.Move(temporary, savePath); }
                    catch (PlatformNotSupportedException) { File.Delete(savePath); File.Move(temporary, savePath); }
                }
                else File.Move(temporary, savePath);

                Debug.Log($"RUN SAVE: path={savePath} depth={data.Depth} location={data.LocationDepth} room={data.RoomInLocation} qa_isolated={qaIsolated}");
            }
            catch (Exception exception)
            {
                Debug.LogError($"RUN SAVE ERROR: path={savePath} error={exception.Message}");
                try { if (File.Exists(temporary)) File.Delete(temporary); } catch { }
            }
        }

        /// <summary>Load the saved run, or null if no save exists or it is invalid.</summary>
        public static RunSaveData LoadRun()
        {
            EnsurePath();
            if (!File.Exists(savePath)) return null;

            try
            {
                string json = File.ReadAllText(savePath, Encoding.UTF8);
                RunSaveData data = JsonUtility.FromJson<RunSaveData>(json);
                if (data == null || data.Version != Version)
                    throw new InvalidDataException("Unsupported or incomplete run save JSON");
                Debug.Log($"RUN LOAD: path={savePath} depth={data.Depth} location={data.LocationDepth} room={data.RoomInLocation} qa_isolated={qaIsolated}");
                return data;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"RUN SAVE CORRUPT: {exception.Message}; backing up and discarding");
                try
                {
                    string backup = savePath + ".corrupt-" +
                        DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture) + ".bak";
                    File.Copy(savePath, backup, false);
                    Debug.Log($"RUN SAVE CORRUPT BACKUP: path={backup}");
                }
                catch (Exception backupError)
                {
                    Debug.LogWarning($"RUN SAVE CORRUPT BACKUP FAILED: {backupError.Message}");
                }
                try { File.Delete(savePath); } catch { }
                return null;
            }
        }

        /// <summary>Delete the saved run (e.g. after a completed run or new run start).</summary>
        public static void DeleteRun()
        {
            EnsurePath();
            if (File.Exists(savePath))
            {
                try { File.Delete(savePath); Debug.Log($"RUN SAVE DELETED: path={savePath}"); } catch { }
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
