using System;
using System.Collections.Generic;
using System.IO;
using CubeRift;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class UpgradeIconSetup
{
    private const string MainScenePath = "Assets/Scenes/Main.unity";
    private const string IconFolder = "Assets/Art/UI/UpgradeIcons";
    private const string ResourcesFolder = "Assets/Resources";
    private const string CatalogAssetPath = ResourcesFolder + "/" + UpgradeIconCatalog.AssetName + ".asset";

    [MenuItem("CubeRift/Setup Upgrade Icons And Cards")]
    public static string Apply()
    {
        UpgradeIconCatalog catalog = EnsureCatalog();
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != MainScenePath)
            return "UPGRADE UI: open Assets/Scenes/Main.unity, then run CubeRift/Setup Upgrade Icons And Cards";

        HudController hud = Object.FindFirstObjectByType<HudController>(FindObjectsInactive.Include);
        if (hud == null) throw new InvalidOperationException("UPGRADE UI: HudController not found in Main.unity");

        SerializedObject serializedHud = new SerializedObject(hud);
        UnityEngine.UI.Button[] buttons = new UnityEngine.UI.Button[3];
        for (int i = 0; i < buttons.Length; i++)
        {
            SerializedProperty property = serializedHud.FindProperty("upgradeButton" + i);
            buttons[i] = property != null ? property.objectReferenceValue as UnityEngine.UI.Button : null;
            if (buttons[i] == null)
                throw new InvalidOperationException($"UPGRADE UI: HudController.upgradeButton{i} is not assigned");
        }

        serializedHud.FindProperty("upgradeIconCatalog").objectReferenceValue = catalog;
        serializedHud.ApplyModifiedPropertiesWithoutUndo();

        for (int i = 0; i < buttons.Length; i++)
        {
            UpgradeCardView view = UpgradeCardView.CreateOrUpdate(buttons[i], i + 1);
            RectTransform rect = buttons[i].GetComponent<RectTransform>();
            Place(rect, new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 490f, -20f), UpgradeCardView.CardSize);
            EditorUtility.SetDirty(view);
            EditorUtility.SetDirty(buttons[i]);
        }

        RectTransform upgradeCard = buttons[0].transform.parent as RectTransform;
        if (upgradeCard == null || upgradeCard.name != "UpgradeCard")
            throw new InvalidOperationException("UPGRADE UI: expected buttons to be direct children of UpgradeCard");
        upgradeCard.sizeDelta = new Vector2(1540f, 690f);

        EditorUtility.SetDirty(hud);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, MainScenePath);
        string message = $"UPGRADE UI READY: {UpgradeIconCatalog.ExpectedEntryCount} sprites, catalog bound, 3 cards updated";
        Debug.Log(message);
        return message;
    }

    public static UpgradeIconCatalog EnsureCatalog()
    {
        EnsureFolder(IconFolder);
        EnsureFolder(ResourcesFolder);
        List<UpgradeIconCatalog.Entry> entries = new List<UpgradeIconCatalog.Entry>(UpgradeIconCatalog.ExpectedEntryCount);
        HeroUpgradeId[] upgrades = (HeroUpgradeId[])Enum.GetValues(typeof(HeroUpgradeId));
        HeroClass[] classes = (HeroClass[])Enum.GetValues(typeof(HeroClass));

        for (int classIndex = 0; classIndex < classes.Length; classIndex++)
        {
            for (int upgradeIndex = 0; upgradeIndex < upgrades.Length; upgradeIndex++)
            {
                if (upgrades[upgradeIndex] == HeroUpgradeId.KeenEye) continue; // Shares the Fury icon.
                string fileName = IconFileName(upgrades[upgradeIndex], classes[classIndex]);
                string assetPath = IconFolder + "/" + fileName;
                if (!File.Exists(assetPath))
                    throw new FileNotFoundException(
                        "UPGRADE UI: missing source icon. Run python SourceAssets/UI/generate_upgrade_icons.py", assetPath);

                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("UPGRADE UI: TextureImporter unavailable for " + assetPath);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 512;
                importer.SaveAndReimport();

                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (sprite == null) throw new InvalidOperationException("UPGRADE UI: sprite import failed for " + assetPath);
                entries.Add(new UpgradeIconCatalog.Entry(upgrades[upgradeIndex], classes[classIndex], sprite));
            }
        }

        if (entries.Count != UpgradeIconCatalog.ExpectedEntryCount)
            throw new InvalidOperationException($"UPGRADE UI: expected 27 entries, found {entries.Count}");

        UpgradeIconCatalog catalog = AssetDatabase.LoadAssetAtPath<UpgradeIconCatalog>(CatalogAssetPath);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<UpgradeIconCatalog>();
            catalog.SetEntries(entries.ToArray());
            AssetDatabase.CreateAsset(catalog, CatalogAssetPath);
        }
        else
        {
            catalog.SetEntries(entries.ToArray());
            EditorUtility.SetDirty(catalog);
        }

        AssetDatabase.SaveAssets();
        return catalog;
    }

    private static string IconFileName(HeroUpgradeId upgrade, HeroClass heroClass)
    {
        string upgradeName = SnakeCase(upgrade.ToString());
        return upgradeName + "_" + heroClass.ToString().ToLowerInvariant() + ".png";
    }

    private static string SnakeCase(string value)
    {
        System.Text.StringBuilder result = new System.Text.StringBuilder(value.Length + 4);
        for (int i = 0; i < value.Length; i++)
        {
            char character = value[i];
            if (i > 0 && char.IsUpper(character)) result.Append('_');
            result.Append(char.ToLowerInvariant(character));
        }
        return result.ToString();
    }

    private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
