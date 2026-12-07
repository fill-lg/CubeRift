using CubeRift;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SecondaryAbilityHudSetup
{
    private const string ScenePath = "Assets/Scenes/Main.unity";

    [MenuItem("CubeRift/Setup Secondary Ability HUD")]
    public static string Apply()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameObject status = GameObject.Find("GameUI/HudScreen/PlayerStatus");
        HudController controller = Object.FindAnyObjectByType<HudController>();
        if (status == null || controller == null) return "SECONDARY HUD ERROR: PlayerStatus or HudController missing";

        RectTransform statusRect = status.GetComponent<RectTransform>();
        statusRect.sizeDelta = new Vector2(statusRect.sizeDelta.x, 248f);

        TMP_Text primaryText = status.transform.Find("AbilityText")?.GetComponent<TMP_Text>();
        Transform primaryBar = status.transform.Find("AbilityCooldownBack");
        if (primaryText == null || primaryBar == null) return "SECONDARY HUD ERROR: primary ability controls missing";

        Transform secondaryText = status.transform.Find("SecondaryAbilityText");
        if (secondaryText == null)
        {
            secondaryText = Object.Instantiate(primaryText.gameObject, status.transform, false).transform;
            secondaryText.name = "SecondaryAbilityText";
        }
        RectTransform secondaryTextRect = secondaryText.GetComponent<RectTransform>();
        secondaryTextRect.anchoredPosition = new Vector2(20f, -149f);
        TMP_Text secondaryTmp = secondaryText.GetComponent<TMP_Text>();
        secondaryTmp.text = "E  SECOND SKILL READY";

        Transform secondaryBar = status.transform.Find("SecondaryAbilityCooldownBack");
        if (secondaryBar == null)
        {
            secondaryBar = Object.Instantiate(primaryBar.gameObject, status.transform, false).transform;
            secondaryBar.name = "SecondaryAbilityCooldownBack";
        }
        secondaryBar.GetComponent<RectTransform>().anchoredPosition = new Vector2(20f, -174f);
        Transform oldFill = secondaryBar.Find("AbilityCooldownFill");
        Transform newFill = secondaryBar.Find("SecondaryAbilityCooldownFill");
        if (oldFill != null)
        {
            oldFill.name = "SecondaryAbilityCooldownFill";
            newFill = oldFill;
        }
        if (newFill == null) return "SECONDARY HUD ERROR: cloned cooldown fill missing";
        Image fill = newFill.GetComponent<Image>();
        fill.color = new Color(0.35f, 0.88f, 0.78f);
        fill.fillAmount = 1f;

        RectTransform experienceBar = status.transform.Find("ExperienceBack")?.GetComponent<RectTransform>();
        RectTransform experienceText = status.transform.Find("ExperienceText")?.GetComponent<RectTransform>();
        if (experienceBar == null || experienceText == null) return "SECONDARY HUD ERROR: experience controls missing";
        experienceBar.anchoredPosition = new Vector2(20f, -191f);
        experienceText.anchoredPosition = new Vector2(20f, -210f);

        SerializedObject serialized = new SerializedObject(controller);
        serialized.FindProperty("secondaryAbilityText").objectReferenceValue = secondaryTmp;
        serialized.FindProperty("secondaryAbilityFill").objectReferenceValue = fill;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(controller);

        TMP_Text controls = GameObject.Find("GameUI/TitleScreen/Controls")?.GetComponent<TMP_Text>();
        if (controls != null)
            controls.text = "WASD - MOVE     MOUSE - CAMERA     LMB - ATTACK     RMB - ABILITY     E - SECOND SKILL\n" +
                            "SPACE - DODGE     Q / MMB - TARGET     ESC - PAUSE     F9 - FPS";

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        const string result = "SECONDARY HUD READY: E text/cooldown bound, XP shifted, controls updated";
        Debug.Log(result);
        return result;
    }
}
