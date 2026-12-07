using CubeRift;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class SquadEncounterSetup
{
    [MenuItem("CubeRift/Setup Squad Enemies")]
    public static string Apply()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/Main.unity") scene = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
        RiftRunController run = Object.FindAnyObjectByType<RiftRunController>();
        Health player = GameObject.FindGameObjectWithTag("Player")?.GetComponent<Health>();
        GameObject orc = null;
        GameObject caster = null;
        foreach (EnemyUnit candidate in Object.FindObjectsByType<EnemyUnit>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (candidate.name == "Orc") orc = candidate.gameObject;
            else if (candidate.name == "DemonCaster") caster = candidate.gameObject;
        }
        if (run == null || player == null || orc == null || caster == null) return "SQUAD SETUP ERROR: base scene references missing";

        GameObject support = GameObject.Find("ShieldSupport");
        if (support == null) support = CreateSpecialist(caster, player, EnemyArchetype.ShieldSupport);
        GameObject flanker = GameObject.Find("Flanker");
        if (flanker == null) flanker = CreateSpecialist(orc, player, EnemyArchetype.Flanker);
        Bind(run, "initialShieldSupport", support.GetComponent<Health>());
        Bind(run, "initialFlanker", flanker.GetComponent<Health>());
        GameDataSetup.AssignReferences(run, "enemyDefinitions", GameDataSetup.EnsureEnemyDefinitions());
        support.SetActive(false);
        flanker.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return "SQUAD SETUP READY: ShieldSupport and Flanker templates bound; six combat definitions";
    }

    public static GameObject CreateSpecialist(GameObject source, Health player, EnemyArchetype kind)
    {
        bool support = kind == EnemyArchetype.ShieldSupport;
        GameObject enemy = Object.Instantiate(source);
        enemy.name = support ? "ShieldSupport" : "Flanker";
        enemy.transform.rotation = Quaternion.identity;
        if (enemy.GetComponent<OrcBrain>() != null) Object.DestroyImmediate(enemy.GetComponent<OrcBrain>());
        if (enemy.GetComponent<DemonBrain>() != null) Object.DestroyImmediate(enemy.GetComponent<DemonBrain>());
        EnemyUnit unit = enemy.GetComponent<EnemyUnit>();
        unit.Configure(kind, support ? "WARDEN / SHIELD SUPPORT" : "STALKER / RIFT FLANKER");
        Transform visual = enemy.transform.Find("VisualRoot");
        if (support)
        {
            Remove(visual, "DemonWing_-1");
            Remove(visual, "DemonWing_1");
        }
        else Remove(visual, "RightArmPivot/OrcCleaver");

        Material body = MakeMaterial(support ? "SupportBody" : "FlankerBody", support ? Hex("28666C") : Hex("633844"), 0.1f, 0.3f);
        Material armor = MakeMaterial(support ? "SupportArmor" : "FlankerArmor", support ? Hex("20384A") : Hex("252C3D"), 0.5f, 0.4f);
        Material glow = MakeMaterial(support ? "SupportGlow" : "FlankerGlow", support ? Hex("52E8DD") : Hex("FF6552"), 0.2f, 0.4f, 1.6f);
        foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
        {
            string materialName = renderer.sharedMaterial != null ? renderer.sharedMaterial.name : "";
            if (materialName.Contains("Eye")) continue;
            if (materialName.Contains("Trim") || materialName.Contains("Glow") || materialName.Contains("Coral")) renderer.sharedMaterial = glow;
            else if (materialName.Contains("Skin")) renderer.sharedMaterial = body;
            else renderer.sharedMaterial = armor;
        }
        if (support) ShieldSupportVisual.Build(visual, body, armor, glow);
        else FlankerVisual.Build(visual, body, armor, glow);
        Renderer warning = enemy.transform.Find("AttackWarning")?.GetComponent<Renderer>();
        if (warning != null) warning.sharedMaterial = glow;
        VoxelActorAnimator animator = enemy.GetComponent<VoxelActorAnimator>();
        animator.ConfigureClass(support ? HeroClass.Mage : HeroClass.Warrior);
        NavMeshAgentAgentSetup(enemy, support);
        return enemy;
    }

    private static void NavMeshAgentAgentSetup(GameObject enemy, bool support)
    {
        UnityEngine.AI.NavMeshAgent agent = enemy.GetComponent<UnityEngine.AI.NavMeshAgent>();
        agent.radius = support ? 0.42f : 0.36f;
        agent.height = 1.8f;
        agent.stoppingDistance = support ? 0.35f : 0.15f;
        if (support) enemy.AddComponent<ShieldSupportBrain>();
        else enemy.AddComponent<FlankerBrain>();
    }

    private static void Remove(Transform root, string path)
    {
        Transform child = root.Find(path);
        if (child != null) Object.DestroyImmediate(child.gameObject);
    }

    private static Material MakeMaterial(string name, Color color, float metallic, float smoothness, float emission = 0f)
    {
        string path = $"Assets/Art/Materials/{name}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", color * emission);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void Bind(Component target, string field, Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(field);
        if (property == null) throw new System.Exception($"Missing field {target.GetType().Name}.{field}");
        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Color Hex(string value) => ColorUtility.TryParseHtmlString("#" + value, out Color color) ? color : Color.magenta;
}
