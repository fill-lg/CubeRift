using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace CubeRift
{
    /// <summary>Immutable settings value passed to runtime consumers.</summary>
    public sealed class GameSettingsSnapshot
    {
        public int Version { get; }
        public string Language { get; }
        public float MusicVolume { get; }
        public float SfxVolume { get; }
        public float CameraSensitivity { get; }
        public int FpsLimit { get; }
        public bool Fullscreen { get; }
        public bool ReducedFlashes { get; }
        public bool CameraShake { get; }

        internal GameSettingsSnapshot(
            int version,
            string language,
            float musicVolume,
            float sfxVolume,
            float cameraSensitivity,
            int fpsLimit,
            bool fullscreen,
            bool reducedFlashes,
            bool cameraShake)
        {
            Version = version;
            Language = language;
            MusicVolume = musicVolume;
            SfxVolume = sfxVolume;
            CameraSensitivity = cameraSensitivity;
            FpsLimit = fpsLimit;
            Fullscreen = fullscreen;
            ReducedFlashes = reducedFlashes;
            CameraShake = cameraShake;
        }
    }

    /// <summary>
    /// Versioned JSON settings. QA runs never use the real profile: -qaOut selects
    /// &lt;qaOut&gt;/settings.json, and a QA run without -qaOut gets a unique local file.
    /// </summary>
    public static class GameSettings
    {
        public const int Version = 1;
        public const float MinCameraSensitivity = 0.25f;
        public const float MaxCameraSensitivity = 3f;
        public const int DefaultFpsLimit = 240;
        public const int UnlimitedFpsLimit = -1;

        public static IReadOnlyList<int> FpsLimitOptions { get; } =
            Array.AsReadOnly(new[] { 30, 60, 120, 144, DefaultFpsLimit, UnlimitedFpsLimit });

        [Serializable]
        private sealed class SettingsData
        {
            public int Version = GameSettings.Version;
            public string Language = "en";
            public float MusicVolume = 0.42f;
            public float SfxVolume = 0.72f;
            public float CameraSensitivity = 1f;
            public int FpsLimit = DefaultFpsLimit;
            public bool Fullscreen;
            public bool ReducedFlashes;
            public bool CameraShake = true;

            public SettingsData Clone() => (SettingsData)MemberwiseClone();
        }

        private static SettingsData data;
        private static GameSettingsSnapshot current;
        private static string savePath;
        private static bool qaIsolated;

        public static event Action Changed;

        public static GameSettingsSnapshot Current
        {
            get
            {
                EnsureLoaded();
                return current;
            }
        }

        public static string CurrentSavePath
        {
            get
            {
                EnsureLoaded();
                return savePath;
            }
        }

        public static bool IsQaIsolated
        {
            get
            {
                EnsureLoaded();
                return qaIsolated;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot() => EnsureLoaded();

        public static void SetLanguage(string value) =>
            Update(settings => settings.Language = Localization.NormalizeLanguage(value));

        public static void SetMusicVolume(float value) =>
            Update(settings => settings.MusicVolume = Unit(value, 0.42f));

        public static void SetSfxVolume(float value) =>
            Update(settings => settings.SfxVolume = Unit(value, 0.72f));

        public static void SetCameraSensitivity(float value) =>
            Update(settings => settings.CameraSensitivity = Sensitivity(value));

        public static void SetFpsLimit(int value) =>
            Update(settings => settings.FpsLimit = NormalizeFpsLimit(value));

        public static void SetFullscreen(bool value) =>
            Update(settings => settings.Fullscreen = value);

        public static void SetReducedFlashes(bool value) =>
            Update(settings => settings.ReducedFlashes = value);

        public static void SetCameraShake(bool value) =>
            Update(settings => settings.CameraShake = value);

        private static void Update(Action<SettingsData> change)
        {
            EnsureLoaded();
            SettingsData next = data.Clone();
            change(next);
            Validate(next);
            if (Equal(data, next)) return;

            data = next;
            current = Snapshot(data);
            ApplyFpsLimit(current.FpsLimit);
            SaveLoaded();
            Localization.SetLanguageFromSettings(data.Language);
            Changed?.Invoke();
        }

        private static void EnsureLoaded()
        {
            if (data != null) return;

            savePath = ResolveSavePath();
            bool recovered = false;
            if (File.Exists(savePath))
            {
                try
                {
                    string json = File.ReadAllText(savePath, Encoding.UTF8);
                    SettingsData loaded = JsonUtility.FromJson<SettingsData>(json);
                    if (loaded == null || loaded.Version != Version)
                        throw new InvalidDataException("Unsupported or incomplete settings JSON");
                    Validate(loaded);
                    data = loaded;
                }
                catch (Exception exception)
                {
                    recovered = true;
                    Debug.LogWarning($"SETTINGS CORRUPT: {exception.Message}; backing up and restoring defaults");
                    try
                    {
                        string backup = savePath + ".corrupt-" +
                            DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture) + ".bak";
                        File.Copy(savePath, backup, false);
                        Debug.Log($"SETTINGS CORRUPT BACKUP: path={backup}");
                    }
                    catch (Exception backupError)
                    {
                        Debug.LogWarning($"SETTINGS CORRUPT BACKUP FAILED: {backupError.Message}");
                    }
                }
            }

            if (data == null)
            {
                data = new SettingsData();
                current = Snapshot(data);
                SaveLoaded();
            }

            Validate(data);
            current = Snapshot(data);
            ApplyFpsLimit(current.FpsLimit);
            Localization.SetLanguageFromSettings(data.Language);
            Debug.Log($"SETTINGS LOADED: recovered={(recovered ? 1 : 0)} path={savePath} {QaTel()}");
        }

        private static void SaveLoaded()
        {
            if (data == null || string.IsNullOrEmpty(savePath)) return;
            string temporary = savePath + ".tmp";
            try
            {
                string directory = Path.GetDirectoryName(savePath);
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
                File.WriteAllText(temporary, JsonUtility.ToJson(data, true), new UTF8Encoding(false));

                if (File.Exists(savePath))
                {
                    try
                    {
                        File.Replace(temporary, savePath, null);
                    }
                    catch (Exception exception) when (exception is IOException || exception is PlatformNotSupportedException)
                    {
                        // Fallback for filesystems without File.Replace support.
                        File.Delete(savePath);
                        File.Move(temporary, savePath);
                    }
                }
                else File.Move(temporary, savePath);

                Debug.Log($"SETTINGS SAVED: path={savePath} {QaTel()}");
            }
            catch (Exception exception)
            {
                Debug.LogError($"SETTINGS SAVE ERROR: path={savePath} error={exception.Message}");
                try { if (File.Exists(temporary)) File.Delete(temporary); }
                catch { }
            }
        }

        private static string ResolveSavePath()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            string output = ArgumentValue(arguments, "-qaOut");
            if (!string.IsNullOrWhiteSpace(output))
            {
                qaIsolated = true;
                return Path.Combine(Path.GetFullPath(output), "settings.json");
            }

            bool qa = HasArgument(arguments, "-qaSteps") || HasArgument(arguments, "-qaStepsFile");
            if (qa)
            {
                qaIsolated = true;
                return Path.Combine(Directory.GetCurrentDirectory(), "QA",
                    "settings-" + Guid.NewGuid().ToString("N") + ".json");
            }

            qaIsolated = false;
            return Path.Combine(Application.persistentDataPath, "settings.json");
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

        private static void Validate(SettingsData settings)
        {
            settings.Version = Version;
            settings.Language = Localization.NormalizeLanguage(settings.Language);
            settings.MusicVolume = Unit(settings.MusicVolume, 0.42f);
            settings.SfxVolume = Unit(settings.SfxVolume, 0.72f);
            settings.CameraSensitivity = Sensitivity(settings.CameraSensitivity);
            settings.FpsLimit = NormalizeFpsLimit(settings.FpsLimit);
        }

        private static int NormalizeFpsLimit(int value)
        {
            for (int i = 0; i < FpsLimitOptions.Count; i++)
                if (FpsLimitOptions[i] == value) return value;
            return DefaultFpsLimit;
        }

        private static void ApplyFpsLimit(int value)
        {
            int fpsLimit = NormalizeFpsLimit(value);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = fpsLimit;
            Debug.Log($"FPS LIMIT APPLIED: fps_limit={fpsLimit} target_fps={Application.targetFrameRate} vsync={QualitySettings.vSyncCount}");
        }

        private static float Unit(float value, float fallback) =>
            float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp01(value);

        private static float Sensitivity(float value) =>
            float.IsNaN(value) || float.IsInfinity(value)
                ? 1f
                : Mathf.Clamp(value, MinCameraSensitivity, MaxCameraSensitivity);

        private static GameSettingsSnapshot Snapshot(SettingsData settings) => new GameSettingsSnapshot(
            settings.Version,
            settings.Language,
            settings.MusicVolume,
            settings.SfxVolume,
            settings.CameraSensitivity,
            settings.FpsLimit,
            settings.Fullscreen,
            settings.ReducedFlashes,
            settings.CameraShake);

        private static bool Equal(SettingsData left, SettingsData right) =>
            left.Version == right.Version &&
            left.Language == right.Language &&
            Mathf.Approximately(left.MusicVolume, right.MusicVolume) &&
            Mathf.Approximately(left.SfxVolume, right.SfxVolume) &&
            Mathf.Approximately(left.CameraSensitivity, right.CameraSensitivity) &&
            left.FpsLimit == right.FpsLimit &&
            left.Fullscreen == right.Fullscreen &&
            left.ReducedFlashes == right.ReducedFlashes &&
            left.CameraShake == right.CameraShake;

        public static string QaTel()
        {
            EnsureLoaded();
            return string.Format(CultureInfo.InvariantCulture,
                "version={0} language={1} music={2:0.00} sfx={3:0.00} sensitivity={4:0.00} " +
                "fullscreen={5} reduced_flashes={6} camera_shake={7} fps_limit={8} qa_isolated={9}",
                current.Version,
                current.Language,
                current.MusicVolume,
                current.SfxVolume,
                current.CameraSensitivity,
                current.Fullscreen ? 1 : 0,
                current.ReducedFlashes ? 1 : 0,
                current.CameraShake ? 1 : 0,
                current.FpsLimit,
                qaIsolated ? 1 : 0);
        }
    }
}
