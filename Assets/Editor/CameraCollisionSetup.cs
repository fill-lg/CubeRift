using CubeRift;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CameraCollisionSetup
{
    private const string ScenePath = "Assets/Scenes/Main.unity";

    [MenuItem("CubeRift/Setup Combat Camera Collision")]
    public static string Apply()
    {
        if (!EnsureEnemyLayer()) return "CAMERA SETUP ERROR: layer 8 is reserved by another layer";

        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        int enemyCount = 0;
        EnemyUnit[] enemies = Object.FindObjectsByType<EnemyUnit>(FindObjectsInactive.Include);
        foreach (EnemyUnit enemy in enemies)
        {
            Collider[] colliders = enemy.GetComponentsInChildren<Collider>(true);
            foreach (Collider collider in colliders)
            {
                collider.gameObject.layer = EnemyUnit.CollisionLayer;
                EditorUtility.SetDirty(collider.gameObject);
            }
            enemy.gameObject.layer = EnemyUnit.CollisionLayer;
            EditorUtility.SetDirty(enemy.gameObject);
            enemyCount++;
        }

        ThirdPersonCameraRig rig = Object.FindAnyObjectByType<ThirdPersonCameraRig>();
        CinemachineDeoccluder deoccluder = rig != null ? rig.GetComponent<CinemachineDeoccluder>() : null;
        if (rig == null || deoccluder == null) return "CAMERA SETUP ERROR: gameplay rig or deoccluder missing";

        deoccluder.CollideAgainst = 1;
        deoccluder.TransparentLayers = 1 << EnemyUnit.CollisionLayer;
        deoccluder.IgnoreTag = "Player";
        EditorUtility.SetDirty(deoccluder);

        SerializedObject serializedRig = new SerializedObject(rig);
        serializedRig.FindProperty("deoccluder").objectReferenceValue = deoccluder;
        serializedRig.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(rig);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        string result = $"CAMERA SETUP READY: enemy_layer={EnemyUnit.CollisionLayer} enemies={enemyCount} world_collision=Default";
        Debug.Log(result);
        return result;
    }

    private static bool EnsureEnemyLayer()
    {
        string existing = LayerMask.LayerToName(EnemyUnit.CollisionLayer);
        if (!string.IsNullOrEmpty(existing) && existing != "Enemy") return false;
        if (existing == "Enemy") return true;

        SerializedObject tagManager = new SerializedObject(
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");
        SerializedProperty enemyLayer = layers.GetArrayElementAtIndex(EnemyUnit.CollisionLayer);
        enemyLayer.stringValue = "Enemy";
        tagManager.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        return true;
    }
}
