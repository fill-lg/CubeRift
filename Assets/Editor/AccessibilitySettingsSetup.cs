using CubeRift;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Explicit uGUI builder. It never opens/saves a scene; call Build(canvas) from integration
/// or select a Canvas and use the menu item. Existing project setup files are not modified.
/// </summary>
public static class AccessibilitySettingsSetup
{
    private const string CyrillicFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset";
    private static TMP_FontAsset uiFont;

    [MenuItem("CubeRift/Build Settings Overlay (Selected Canvas)")]
    public static void BuildSelected()
    {
        Canvas canvas = Selection.activeGameObject != null
            ? Selection.activeGameObject.GetComponentInParent<Canvas>()
            : null;
        if (canvas == null)
        {
            Debug.LogWarning("SETTINGS UI: select a Canvas or one of its children first");
            return;
        }
        Build(canvas);
    }

    public static SettingsPanelController Rebuild(Canvas canvas)
    {
        if (canvas == null) throw new System.ArgumentNullException(nameof(canvas));
        SettingsPanelController existing = canvas.GetComponentInChildren<SettingsPanelController>(true);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);
        return Build(canvas);
    }

    public static SettingsPanelController Build(Canvas canvas)
    {
        if (canvas == null) throw new System.ArgumentNullException(nameof(canvas));
        SettingsPanelController existing = canvas.GetComponentInChildren<SettingsPanelController>(true);
        if (existing != null)
        {
            Debug.Log("SETTINGS UI: existing SettingsPanelController reused");
            return existing;
        }

        uiFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(CyrillicFontPath);
        if (uiFont == null)
            Debug.LogWarning($"SETTINGS UI: dynamic Cyrillic font not found at {CyrillicFontPath}; TMP default will be used");

        EnsureCanvas(canvas);
        EnsureEventSystem();

        RectTransform root = FullRect("SettingsPanel", canvas.transform);
        GameObject overlay = FullRect("Overlay", root.gameObject.transform).gameObject;
        UnityEngine.UI.Image shade = overlay.AddComponent<UnityEngine.UI.Image>();
        shade.color = new Color(0.012f, 0.022f, 0.045f, 0.92f);
        shade.raycastTarget = true;

        UnityEngine.UI.Image card = Panel("SettingsCard", overlay.transform,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 990f), Hex("09121F"));
        card.raycastTarget = true;

        MakeText("Title", card.transform, "settings.title", 48f, Color.white,
            new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(810f, 66f), FontStyles.Bold);
        UnityEngine.UI.Image accent = Panel("Accent", card.transform,
            new Vector2(0.5f, 1f), new Vector2(0f, -103f), new Vector2(816f, 3f), Hex("59E1E8"));
        accent.raycastTarget = false;

        Slider music = MakeSliderRow(card.transform, "Music", "settings.music", -126f, 0f, 1f);
        Slider sfx = MakeSliderRow(card.transform, "Sfx", "settings.sfx", -214f, 0f, 1f);
        Slider sensitivity = MakeSliderRow(card.transform, "Sensitivity", "settings.camera_sensitivity",
            -302f, GameSettings.MinCameraSensitivity, GameSettings.MaxCameraSensitivity);

        MakeText("FpsLimitLabel", card.transform, "settings.fps_limit", 23f, Hex("F4F7FA"),
            new Vector2(0f, 1f), new Vector2(42f, -386f), new Vector2(430f, 64f));
        Button fpsLimit = MakeButton("FpsLimitButton", card.transform, null,
            new Vector2(1f, 1f), new Vector2(-42f, -394f), new Vector2(370f, 50f), false, false);
        TMP_Text fpsLimitValue = fpsLimit.GetComponentInChildren<TMP_Text>(true);

        Toggle fullscreen = MakeToggleRow(card.transform, "Fullscreen", "settings.fullscreen", -460f);
        Toggle reducedFlashes = MakeToggleRow(card.transform, "ReducedFlashes", "settings.reduced_flashes", -526f);
        Toggle cameraShake = MakeToggleRow(card.transform, "CameraShake", "settings.camera_shake", -592f);

        Button language = MakeButton("LanguageButton", card.transform, "settings.language_toggle",
            new Vector2(0.5f, 1f), new Vector2(0f, -678f), new Vector2(816f, 62f), true);
        MakeText("AccessibilityHint", card.transform, "settings.accessibility_hint", 18f, Hex("B7C9D8"),
            new Vector2(0.5f, 1f), new Vector2(0f, -762f), new Vector2(806f, 68f));
        Button back = MakeButton("BackButton", card.transform, "settings.back",
            new Vector2(0.5f, 1f), new Vector2(0f, -858f), new Vector2(816f, 64f), false);

        ChainNavigation(new Selectable[]
        {
            music, sfx, sensitivity, fpsLimit, fullscreen, reducedFlashes, cameraShake, language, back
        });

        SettingsPanelController controller = root.gameObject.AddComponent<SettingsPanelController>();
        SerializedObject serialized = new SerializedObject(controller);
        Bind(serialized, "overlay", overlay);
        Bind(serialized, "firstSelected", music);
        Bind(serialized, "musicSlider", music);
        Bind(serialized, "sfxSlider", sfx);
        Bind(serialized, "sensitivitySlider", sensitivity);
        Bind(serialized, "fpsLimitButton", fpsLimit);
        Bind(serialized, "fpsLimitValueLabel", fpsLimitValue);
        Bind(serialized, "fullscreenToggle", fullscreen);
        Bind(serialized, "reducedFlashesToggle", reducedFlashes);
        Bind(serialized, "cameraShakeToggle", cameraShake);
        Bind(serialized, "languageButton", language);
        Bind(serialized, "backButton", back);
        serialized.ApplyModifiedPropertiesWithoutUndo();

        overlay.SetActive(false);
        root.SetAsLastSibling();
        EditorUtility.SetDirty(controller);
        Debug.Log("SETTINGS UI READY: overlay built with EN/RU TMP text, explicit navigation and runtime callbacks");
        return controller;
    }

    private static void EnsureCanvas(Canvas canvas)
    {
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        if (canvas.GetComponent<GraphicRaycaster>() == null)
            Undo.AddComponent<GraphicRaycaster>(canvas.gameObject);

        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null)
        {
            scaler = Undo.AddComponent<CanvasScaler>(canvas.gameObject);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }
    }

    private static void EnsureEventSystem()
    {
        EventSystem[] systems = Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (systems.Length > 0) return;
        GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        Undo.RegisterCreatedObjectUndo(eventSystem, "Build Settings Overlay");
    }

    private static Slider MakeSliderRow(Transform parent, string name, string key, float y, float min, float max)
    {
        MakeText(name + "Label", parent, key, 23f, Hex("F4F7FA"),
            new Vector2(0f, 1f), new Vector2(42f, y), new Vector2(430f, 64f));

        GameObject root = NewUi(name + "Slider", parent);
        Place(root.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-42f, y - 8f), new Vector2(370f, 50f));
        UnityEngine.UI.Image hitArea = root.AddComponent<UnityEngine.UI.Image>();
        hitArea.color = new Color(0.08f, 0.14f, 0.23f, 0.08f);
        hitArea.raycastTarget = true;
        Slider slider = root.AddComponent<Slider>();
        slider.minValue = min;
        slider.maxValue = max;
        slider.wholeNumbers = false;
        slider.direction = Slider.Direction.LeftToRight;

        UnityEngine.UI.Image track = Panel("Track", root.transform,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(370f, 12f), Hex("263B52"));
        track.raycastTarget = false;

        RectTransform fillArea = FullRect("FillArea", root.transform);
        UnityEngine.UI.Image fill = Panel("Fill", fillArea,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(370f, 12f), Hex("59E1E8"));
        Stretch(fill.rectTransform, new Vector2(0f, 6f), new Vector2(0f, -6f));
        fill.raycastTarget = false;

        RectTransform handleArea = FullRect("HandleSlideArea", root.transform);
        UnityEngine.UI.Image handle = Panel("Handle", handleArea,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 30f), Color.white);
        handle.raycastTarget = true;

        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.colors = ControlColors();
        slider.value = min;
        return slider;
    }

    private static Toggle MakeToggleRow(Transform parent, string name, string key, float y)
    {
        GameObject root = NewUi(name + "Toggle", parent);
        Place(root.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(816f, 58f));
        UnityEngine.UI.Image row = root.AddComponent<UnityEngine.UI.Image>();
        row.color = Hex("14243A");
        row.raycastTarget = true;
        Toggle toggle = root.AddComponent<Toggle>();
        toggle.targetGraphic = row;
        toggle.colors = ControlColors();

        MakeText("Label", root.transform, key, 23f, Hex("F4F7FA"),
            new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(690f, 50f));
        UnityEngine.UI.Image box = Panel("Box", root.transform,
            new Vector2(1f, 0.5f), new Vector2(-22f, 0f), new Vector2(38f, 38f), Hex("263B52"));
        box.raycastTarget = false;
        UnityEngine.UI.Image check = Panel("Checkmark", box.transform,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24f, 24f), Hex("59E1E8"));
        check.raycastTarget = false;
        toggle.graphic = check;
        toggle.toggleTransition = Toggle.ToggleTransition.Fade;
        toggle.isOn = false;
        return toggle;
    }

    private static Button MakeButton(string name, Transform parent, string key, Vector2 anchor,
        Vector2 position, Vector2 size, bool primary, bool localizeLabel = true)
    {
        GameObject root = NewUi(name, parent);
        Place(root.GetComponent<RectTransform>(), anchor, position, size);
        UnityEngine.UI.Image image = root.AddComponent<UnityEngine.UI.Image>();
        image.color = primary ? Hex("D99E35") : Hex("1D3049");
        image.raycastTarget = true;
        Button button = root.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = ControlColors();
        colors.normalColor = primary ? Hex("F2B84B") : Hex("1D3049");
        colors.highlightedColor = primary ? Hex("FFD477") : Hex("345671");
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = primary ? Hex("C98B25") : Hex("14243A");
        button.colors = colors;

        TMP_Text label = MakeText("Label", root.transform, key, 25f,
            primary ? Hex("09121F") : Color.white, new Vector2(0.5f, 0.5f), Vector2.zero,
            size - new Vector2(28f, 12f), FontStyles.Bold, localizeLabel);
        label.alignment = TextAlignmentOptions.Center;
        return button;
    }

    private static TMP_Text MakeText(string name, Transform parent, string key, float size, Color color,
        Vector2 anchor, Vector2 position, Vector2 dimensions, FontStyles style = FontStyles.Normal,
        bool localize = true)
    {
        GameObject gameObject = NewUi(name, parent);
        Place(gameObject.GetComponent<RectTransform>(), anchor, position, dimensions);
        TextMeshProUGUI text = gameObject.AddComponent<TextMeshProUGUI>();
        if (uiFont != null) text.font = uiFont;
        text.fontSize = size;
        text.color = color;
        text.fontStyle = style;
        text.alignment = anchor.x == 0f ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        text.text = localize ? Localization.T(key) : string.Empty;

        if (localize)
        {
            LocalizedText localized = gameObject.AddComponent<LocalizedText>();
            localized.Key = key;
            localized.CyrillicFont = uiFont;
        }
        return text;
    }

    private static UnityEngine.UI.Image Panel(string name, Transform parent, Vector2 anchor,
        Vector2 position, Vector2 size, Color color)
    {
        GameObject gameObject = NewUi(name, parent);
        Place(gameObject.GetComponent<RectTransform>(), anchor, position, size);
        UnityEngine.UI.Image image = gameObject.AddComponent<UnityEngine.UI.Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static GameObject NewUi(string name, Transform parent)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform));
        gameObject.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(gameObject, "Build Settings Overlay");
        return gameObject;
    }

    private static RectTransform FullRect(string name, Transform parent)
    {
        GameObject gameObject = NewUi(name, parent);
        RectTransform rect = gameObject.GetComponent<RectTransform>();
        Stretch(rect, Vector2.zero, Vector2.zero);
        return rect;
    }

    private static void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        rect.localScale = Vector3.one;
    }

    private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        rect.localScale = Vector3.one;
    }

    private static ColorBlock ControlColors()
    {
        ColorBlock colors = ColorBlock.defaultColorBlock;
        colors.normalColor = Color.white;
        colors.highlightedColor = Hex("A8EEF2");
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = Hex("59E1E8");
        colors.disabledColor = Hex("536273");
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.1f;
        return colors;
    }

    private static void ChainNavigation(Selectable[] controls)
    {
        for (int i = 0; i < controls.Length; i++)
        {
            Navigation navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = controls[(i - 1 + controls.Length) % controls.Length],
                selectOnDown = controls[(i + 1) % controls.Length]
            };
            controls[i].navigation = navigation;
        }
    }

    private static void Bind(SerializedObject serialized, string property, Object value) =>
        serialized.FindProperty(property).objectReferenceValue = value;

    private static Color Hex(string value) =>
        ColorUtility.TryParseHtmlString("#" + value, out Color color) ? color : Color.magenta;
}
