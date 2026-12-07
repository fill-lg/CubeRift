using System;
using CubeRift;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class DimensionAudioSetup
{
    private const string ScenePath = "Assets/Scenes/Main.unity";
    private const string AudioFolder = "Assets/Audio";

    private static readonly string[] ClipNames =
    {
        "music_overworld", "music_nether", "music_end",
        "ambient_overworld", "ambient_nether", "ambient_end",
        "music_boss", "boss_phase", "boss_slam", "boss_volley", "boss_death",
        "sfx_attack_melee", "sfx_attack_arrow", "sfx_attack_arcane",
        "sfx_ability", "shield_charge", "arrow_rain", "rift_chain",
        "sfx_dodge", "sfx_projectile_hit", "sfx_enemy_death",
        "sfx_ui_confirm", "sfx_ui_pause", "sfx_ui_upgrade", "sfx_rift_open",
        "sfx_victory", "sfx_defeat"
    };

    [MenuItem("CubeRift/Setup Dimension Audio")]
    public static string Apply()
    {
        string importResult = ConfigureImports();
        if (importResult.StartsWith("AUDIO IMPORT ERROR")) return importResult;

        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
                return $"AUDIO SETUP ERROR: scene not found: {ScenePath}";
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        DimensionAudioController controller = UnityEngine.Object.FindAnyObjectByType<DimensionAudioController>();
        if (controller == null)
        {
            GameObject root = new GameObject("DimensionAudio");
            controller = root.AddComponent<DimensionAudioController>();
        }

        SerializedObject serialized = new SerializedObject(controller);
        Bind(serialized, "overworldMusic", "music_overworld");
        Bind(serialized, "netherMusic", "music_nether");
        Bind(serialized, "endMusic", "music_end");
        Bind(serialized, "overworldAmbient", "ambient_overworld");
        Bind(serialized, "netherAmbient", "ambient_nether");
        Bind(serialized, "endAmbient", "ambient_end");
        Bind(serialized, "bossMusic", "music_boss");
        Bind(serialized, "meleeAttack", "sfx_attack_melee");
        Bind(serialized, "arrowAttack", "sfx_attack_arrow");
        Bind(serialized, "arcaneAttack", "sfx_attack_arcane");
        Bind(serialized, "ability", "sfx_ability");
        Bind(serialized, "shieldCharge", "shield_charge");
        Bind(serialized, "arrowRain", "arrow_rain");
        Bind(serialized, "riftChain", "rift_chain");
        Bind(serialized, "dodge", "sfx_dodge");
        Bind(serialized, "projectileImpact", "sfx_projectile_hit");
        Bind(serialized, "enemyDeath", "sfx_enemy_death");
        Bind(serialized, "bossPhase", "boss_phase");
        Bind(serialized, "bossSlam", "boss_slam");
        Bind(serialized, "bossVolley", "boss_volley");
        Bind(serialized, "bossDeath", "boss_death");
        Bind(serialized, "uiConfirm", "sfx_ui_confirm");
        Bind(serialized, "uiPause", "sfx_ui_pause");
        Bind(serialized, "uiUpgrade", "sfx_ui_upgrade");
        Bind(serialized, "riftOpen", "sfx_rift_open");
        Bind(serialized, "victory", "sfx_victory");
        Bind(serialized, "defeat", "sfx_defeat");
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(controller);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        string result = $"AUDIO SETUP READY clips={ClipNames.Length} scene={scene.path} object={controller.gameObject.name}";
        Debug.Log(result);
        return result;
    }

    public static string ConfigureImports()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        if (!AssetDatabase.IsValidFolder(AudioFolder))
            return $"AUDIO IMPORT ERROR: folder not found: {AudioFolder}";
        for (int i = 0; i < ClipNames.Length; i++)
        {
            string path = ClipPath(ClipNames[i]);
            AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) return $"AUDIO IMPORT ERROR: missing WAV or importer: {path}";

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            if (ClipNames[i].StartsWith("music_"))
            {
                settings.loadType = AudioClipLoadType.Streaming;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.68f;
                importer.loadInBackground = true;
            }
            else if (ClipNames[i].StartsWith("ambient_"))
            {
                settings.loadType = AudioClipLoadType.CompressedInMemory;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.48f;
                importer.loadInBackground = true;
            }
            else
            {
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM;
                settings.quality = 1f;
                importer.loadInBackground = false;
            }
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }
        return $"AUDIO IMPORT READY clips={ClipNames.Length} music=Streaming/Vorbis ambient=CompressedInMemory/Vorbis sfx=DecompressOnLoad/PCM";
    }

    private static void Bind(SerializedObject serialized, string fieldName, string clipName)
    {
        SerializedProperty property = serialized.FindProperty(fieldName);
        if (property == null) throw new MissingFieldException(typeof(DimensionAudioController).Name, fieldName);
        property.objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(ClipPath(clipName));
    }

    private static string ClipPath(string clipName) =>
        clipName == "music_boss" || clipName.StartsWith("boss_")
            ? $"{AudioFolder}/Boss/{clipName}.wav"
            : clipName == "shield_charge" || clipName == "arrow_rain" || clipName == "rift_chain"
                ? $"{AudioFolder}/Abilities/{clipName}.wav"
                : $"{AudioFolder}/{clipName}.wav";
}
