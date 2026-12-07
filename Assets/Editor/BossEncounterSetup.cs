using CubeRift;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BossEncounterSetup
{
    private const string ScenePath = "Assets/Scenes/Main.unity";

    [MenuItem("CubeRift/Setup Boss Encounter")]
    public static string Apply()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        HudController hud = Object.FindAnyObjectByType<HudController>();
        if (hud == null) return "BOSS SETUP ERROR: HudController not found";
        BossHudController bossHud = hud.GetComponent<BossHudController>();
        if (bossHud == null) bossHud = hud.gameObject.AddComponent<BossHudController>();
        EditorUtility.SetDirty(bossHud);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return $"BOSS SETUP READY hud={bossHud.gameObject.name} scene={scene.path}";
    }
}
