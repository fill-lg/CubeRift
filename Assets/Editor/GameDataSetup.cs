using System;
using CubeRift;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameDataSetup
{
    private const string DataFolder = "Assets/Data/Combat";

    public static HeroClassDefinition[] EnsureHeroDefinitions()
    {
        HeroClass[] classes = (HeroClass[])Enum.GetValues(typeof(HeroClass));
        HeroClassDefinition[] definitions = new HeroClassDefinition[classes.Length];
        for (int i = 0; i < classes.Length; i++)
        {
            HeroClass kind = classes[i];
            string path = $"{DataFolder}/{kind}.asset";
            HeroClassDefinition definition = AssetDatabase.LoadAssetAtPath<HeroClassDefinition>(path);
            if (definition == null)
            {
                EnsureFolder();
                definition = ScriptableObject.CreateInstance<HeroClassDefinition>();
                definition.Configure(kind);
                AssetDatabase.CreateAsset(definition, path);
            }
            definitions[i] = definition;
        }
        return definitions;
    }

    public static EnemyArchetypeDefinition[] EnsureEnemyDefinitions()
    {
        EnemyArchetype[] kinds = (EnemyArchetype[])Enum.GetValues(typeof(EnemyArchetype));
        EnemyArchetypeDefinition[] definitions = new EnemyArchetypeDefinition[kinds.Length];
        for (int i = 0; i < kinds.Length; i++)
        {
            EnemyArchetype kind = kinds[i];
            string path = $"{DataFolder}/{kind}.asset";
            EnemyArchetypeDefinition definition = AssetDatabase.LoadAssetAtPath<EnemyArchetypeDefinition>(path);
            if (definition == null)
            {
                EnsureFolder();
                definition = ScriptableObject.CreateInstance<EnemyArchetypeDefinition>();
                definition.Configure(kind);
                AssetDatabase.CreateAsset(definition, path);
            }
            definitions[i] = definition;
        }
        return definitions;
    }

    [MenuItem("CubeRift/Create Combat Data And Bind Scene")]
    public static string Apply()
    {
        HeroClassDefinition[] heroes = EnsureHeroDefinitions();
        EnemyArchetypeDefinition[] enemies = EnsureEnemyDefinitions();
        WarriorController warrior = UnityEngine.Object.FindFirstObjectByType<WarriorController>();
        RiftRunController run = UnityEngine.Object.FindFirstObjectByType<RiftRunController>();
        if (warrior == null || run == null) return "GAME DATA ERROR: open Main.unity before binding";
        AssignReferences(warrior, "classDefinitions", heroes);
        AssignReferences(run, "enemyDefinitions", enemies);
        AssetDatabase.SaveAssets();
        Scene scene = SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return $"GAME DATA READY heroes={heroes.Length} enemies={enemies.Length} scene={scene.path}";
    }

    public static void AssignReferences<T>(UnityEngine.Object target, string propertyName, T[] values)
        where T : UnityEngine.Object
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty array = serialized.FindProperty(propertyName);
        if (array == null || !array.isArray) throw new InvalidOperationException($"Missing array {target.name}.{propertyName}");
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
    }

    private static void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Data")) AssetDatabase.CreateFolder("Assets", "Data");
        if (!AssetDatabase.IsValidFolder(DataFolder)) AssetDatabase.CreateFolder("Assets/Data", "Combat");
    }
}
