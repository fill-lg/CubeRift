using CubeRift;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class EnvironmentArtSetup
{
    private const string Root = "Assets/ThirdParty/ambientCG/";

    public static string Apply()
    {
        ConfigureSet("Rock064");
        ConfigureSet("Ground111");
        ConfigureMaterial("Stone", "Rock064", 0.48f, 0.7f, 0.2f);
        ConfigureMaterial("StoneDark", "Rock064", 0.38f, 0.6f, 0.16f);
        ConfigureMaterial("Moss", "Ground111", 0.32f, 0.55f, 0.16f);
        ConfigureMaterial("MossLight", "Ground111", 0.28f, 0.5f, 0.18f);
        EnsureEliteMaterial();

        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != "Assets/Scenes/Main.unity")
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);

        string volumeReport = "volume=missing";
        Volume volume = Object.FindFirstObjectByType<Volume>();
        if (volume != null && volume.sharedProfile != null)
        {
            VolumeProfile profile = volume.sharedProfile;
            volumeReport = $"volume={AssetDatabase.GetAssetPath(profile)} components_before={profile.components.Count}";
            Tonemapping tone = EnsureVolumeComponent<Tonemapping>(profile);
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.Neutral;
            Bloom bloom = EnsureVolumeComponent<Bloom>(profile);
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.05f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.34f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.62f;
            ColorAdjustments color = EnsureVolumeComponent<ColorAdjustments>(profile);
            color.postExposure.overrideState = true;
            color.postExposure.value = 0f;
            color.contrast.overrideState = true;
            color.contrast.value = 7f;
            color.saturation.overrideState = true;
            color.saturation.value = 5f;
            Vignette vignette = EnsureVolumeComponent<Vignette>(profile);
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.12f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.38f;
            EditorUtility.SetDirty(profile);
            volumeReport += $" components_after={profile.components.Count}";
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        return "ENVIRONMENT ART READY stone=Rock064 floor=Ground111 uv=world-scale " + volumeReport;
    }

    private static T EnsureVolumeComponent<T>(VolumeProfile profile) where T : VolumeComponent
    {
        if (!profile.TryGet(out T component))
        {
            component = profile.Add<T>();
            AssetDatabase.AddObjectToAsset(component, profile);
        }
        return component;
    }

    private static void EnsureEliteMaterial()
    {
        const string path = "Assets/Resources/EliteGold.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        Color gold = new Color(1f, 0.63f, 0.12f, 1f);
        material.SetTexture("_BaseMap", null);
        material.SetTexture("_BumpMap", null);
        material.SetTexture("_OcclusionMap", null);
        material.SetColor("_BaseColor", gold);
        material.SetFloat("_Metallic", 0.72f);
        material.SetFloat("_Smoothness", 0.58f);
        material.EnableKeyword("_EMISSION");
        material.DisableKeyword("_NORMALMAP");
        material.DisableKeyword("_OCCLUSIONMAP");
        material.SetColor("_EmissionColor", gold * 1.35f);
        EditorUtility.SetDirty(material);
    }

    private static void ConfigureSet(string id)
    {
        string folder = Root + id + "/";
        ConfigureTexture(folder + id + "_StylizedColor.jpg", false, true);
        ConfigureTexture(folder + id + "_1K-JPG_Color.jpg", false, true);
        ConfigureTexture(folder + id + "_1K-JPG_NormalGL.jpg", true, false);
        ConfigureTexture(folder + id + "_1K-JPG_Roughness.jpg", false, false);
        ConfigureTexture(folder + id + "_1K-JPG_AmbientOcclusion.jpg", false, false);
    }

    private static void ConfigureTexture(string path, bool normal, bool srgb)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            importer = AssetImporter.GetAtPath(path) as TextureImporter;
        }
        if (importer == null) throw new System.IO.FileNotFoundException("Texture importer missing", path);
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = srgb;
        importer.maxTextureSize = 1024;
        importer.mipmapEnabled = true;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Compressed;
        importer.SaveAndReimport();
    }

    private static void ConfigureMaterial(string name, string set, float normalScale, float occlusion, float smoothness)
    {
        string path = "Assets/Art/Materials/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) throw new System.IO.FileNotFoundException("Material missing", path);
        string folder = Root + set + "/";
        material.SetTexture("_BaseMap", Load<Texture2D>(folder + set + "_StylizedColor.jpg"));
        material.SetTexture("_BumpMap", Load<Texture2D>(folder + set + "_1K-JPG_NormalGL.jpg"));
        material.SetTexture("_OcclusionMap", Load<Texture2D>(folder + set + "_1K-JPG_AmbientOcclusion.jpg"));
        material.SetFloat("_BumpScale", normalScale);
        material.SetFloat("_OcclusionStrength", occlusion);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", 0f);
        material.EnableKeyword("_NORMALMAP");
        material.EnableKeyword("_OCCLUSIONMAP");
        EditorUtility.SetDirty(material);
    }

    private static T Load<T>(string path) where T : Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null) throw new System.IO.FileNotFoundException("Asset missing", path);
        return asset;
    }
}
