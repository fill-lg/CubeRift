using CubeRift;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FpsCounterSetup
{
    [MenuItem("CubeRift/Add FPS Counter To Scene")]
    public static string Apply()
    {
        HudController hud = Object.FindFirstObjectByType<HudController>();
        if (hud == null) return "FPS COUNTER ERROR: HudController not found";
        if (hud.GetComponent<FpsCounter>() == null) hud.gameObject.AddComponent<FpsCounter>();
        Scene scene = SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return $"FPS COUNTER READY scene={scene.path} toggle=F9";
    }
}
