using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CubeRift
{
    public sealed partial class SettingsPanelController
    {
        private const float Left = 48f, Right = 742f, Column = 650f;
        private static readonly Color Ink = new Color32(13,23,38,250);
        private static readonly Color Plate = new Color32(30,46,68,255);
        private static readonly Color Track = new Color32(63,82,106,255);
        private static readonly Color Mint = new Color32(98,231,210,255);
        private static readonly Color Gold = new Color32(255,202,105,255);
        private static readonly Color Mist = new Color32(182,201,222,255);

        private RectTransform card;
        private TMP_FontAsset font;
        private TMP_Text musicValue, sfxValue, sensitivityValue;
        private Toggle mute, invert, numbers, fps;
        private Button reset;
        private LocalizedText resetLabel, footerHint;
        private float confirmUntil;

        // Reuse the scene controls, serialized bindings and localization. The decoration has no hit targets.
        private void BuildLayout()
        {
            if (overlay == null || musicSlider == null) return;
            card = (RectTransform)musicSlider.transform.parent;
            card.anchorMin = card.anchorMax = card.pivot = Vector2.one * .5f;
            card.anchoredPosition = Vector2.zero;
            card.sizeDelta = new Vector2(1440,884);
            card.GetComponent<Image>().color = Ink;
            overlay.GetComponent<Image>().color = new Color32(6,14,26,175);
            var title = card.Find("Title").GetComponent<TMP_Text>();
            font = title.font;
            Style(title,128,22,590,68,44,Color.white);
            var stripe = card.Find("Accent").GetComponent<Image>();
            Place(stripe.rectTransform,0,0,1440,5);
            stripe.color = Mint;
            for (int i=0; i<3; i++)
            {
                Block(48,38+i*16,51,5,Gold);
                Block(i==1 ? 76 : 58,33+i*16,12,15,Gold);
            }
            Block(48,107,1344,2,Track);
            StyleButton(languageButton,1078,25,314,63,false);
            Heading("settings.sound",Left,130);
            Heading("settings.display",Right,130);
            Heading("settings.camera",Left,453);
            Heading("settings.combat",Right,509);

            musicValue = SliderRow(musicSlider,"MusicLabel",174);
            sfxValue = SliderRow(sfxSlider,"SfxLabel",267);
            sensitivityValue = SliderRow(sensitivitySlider,"SensitivityLabel",500);
            mute = ExtraToggle("MuteAudioToggle","settings.mute",Left,359,GameSettings.SetMuteAudio);
            invert = ExtraToggle("InvertYToggle","settings.invert_y",Left,593,GameSettings.SetInvertY);
            ToggleRow(cameraShakeToggle,Left,672);

            Style(card.Find("FpsLimitLabel").GetComponent<TMP_Text>(),Right+19,244,308,64,26,Color.white);
            StyleButton(fpsLimitButton,Right+334,244,316,64,false);
            fpsLimitValueLabel.color = Gold;
            DisplayCaption(card,"settings.graphics",Right+19,311,308,64,26,Color.white);
            graphicsButton = DisplayButton(card,"GraphicsButton","",Right+334,311,316,CycleGraphics);
            graphicsLabel = graphicsButton.GetComponentInChildren<TMP_Text>(true);
            Style(graphicsLabel,8,0,300,64,25,Gold,TextAlignmentOptions.Midline);
            ToggleRow(fullscreenToggle,Right,378);
            fps = ExtraToggle("ShowFpsToggle","settings.show_fps",Right,445,GameSettings.SetShowFps);
            numbers = ExtraToggle("DamageNumbersToggle","settings.numbers",Right,550,GameSettings.SetDamageNumbers);
            ToggleRow(reducedFlashesToggle,Right,619);
            var hint = card.Find("AccessibilityHint").GetComponent<TMP_Text>();
            Style(hint,Right+19,685,Column-38,72,21,Mist);
            hint.textWrappingMode = TextWrappingModes.Normal;

            Block(48,767,1344,2,Track);
            reset = Instantiate(backButton,card,false);
            reset.name = "RestoreDefaultsButton";
            resetLabel = reset.GetComponentInChildren<LocalizedText>(true);
            reset.onClick.AddListener(RequestReset);
            StyleButton(reset,Left,793,369,64,false);
            footerHint = Text("SaveHint",430,793,620,64,21,Mist,TextAlignmentOptions.Midline).gameObject.AddComponent<LocalizedText>();
            StyleButton(backButton,1078,793,314,64,true);
            SetResetState(false);
            BuildKeyboardPage();
            BuildDisplayPage();
            ConfigureNavigation();
            FitCard();
        }

        private void OnRectTransformDimensionsChange() => FitCard();

        private void FitCard()
        {
            if (card == null) return;
            var bounds = ((RectTransform)overlay.transform).rect;
            if (bounds.width <= 0f || bounds.height <= 0f) return;
            float scale = Mathf.Min(1f,Mathf.Min(bounds.width / 1500f,bounds.height / 940f));
            card.localScale = Vector3.one * scale;
            if (keyboardPage != null) keyboardPage.localScale = card.localScale;
            if (displayPage != null) displayPage.localScale = card.localScale;
            if (customDialog != null) customDialog.localScale = card.localScale;
            if (previewDialog != null) previewDialog.localScale = card.localScale;
        }

        private static void Place(RectTransform box, float x, float y, float width, float height)
        {
            box.anchorMin = box.anchorMax = box.pivot = Vector2.up;
            box.sizeDelta = new Vector2(width,height);
            box.anchoredPosition = new Vector2(x,-y);
        }

        private static void Style(TMP_Text t, float x, float y, float width, float height,
            float size, Color tint, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            Place(t.rectTransform,x,y,width,height);
            t.raycastTarget = false;
            t.margin = Vector4.zero;
            t.alignment = align;
            t.color = tint;
            t.fontStyle = FontStyles.Bold;
            t.enableAutoSizing = true;
            t.fontSizeMin = 17;
            t.fontSizeMax = size;
            t.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private TMP_Text Text(string name, float x, float y, float width, float height, float size,
            Color tint, TextAlignmentOptions align, Transform parent = null)
        {
            var t = new GameObject(name,typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            t.transform.SetParent(parent != null ? parent : card,false);
            t.font = font;
            Style(t,x,y,width,height,size,tint,align);
            return t;
        }

        private void Block(float x, float y, float width, float height, Color tint, Transform parent = null)
        {
            var part = new GameObject("AccentPixel",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            part.transform.SetParent(parent != null ? parent : card,false);
            Place(part.rectTransform,x,y,width,height);
            part.color = tint;
            part.raycastTarget = false;
        }

        private void Heading(string key, float x, float y, Transform parent = null)
        {
            Block(x,y+7,5,24,Mint,parent);
            var title = Text(key,x+19,y,Column-19,38,26,Mint,TextAlignmentOptions.MidlineLeft,parent);
            title.gameObject.AddComponent<LocalizedText>().Key = key;
        }

        private TMP_Text SliderRow(Slider slider, string name, float y)
        {
            const float width = Column-40;
            Style(card.Find(name).GetComponent<TMP_Text>(),Left+19,y,Column-162,38,25,Color.white);
            var value = Text(name+"Value",Left+Column-142,y,122,38,25,Gold,TextAlignmentOptions.MidlineRight);
            Place((RectTransform)slider.transform,Left+20,y+35,width,48);
            slider.GetComponent<Image>().color = Color.clear;
            var track = slider.transform.Find("Track").GetComponent<Image>();
            Place(track.rectTransform,0,19,width,10);
            track.color = Track;
            slider.fillRect.sizeDelta = new Vector2(0,-38);
            slider.fillRect.anchoredPosition = Vector2.zero;
            slider.fillRect.GetComponent<Image>().color = Mint;
            slider.handleRect.sizeDelta = new Vector2(18,-16);
            slider.handleRect.anchoredPosition = Vector2.zero;
            Colors(slider,Color.white,Gold,Gold);
            return value;
        }

        private static void Colors(Selectable item, Color normal, Color highlight, Color pressed)
        {
            item.targetGraphic.color = Color.white;
            var colors = item.colors;
            colors.colorMultiplier = 1f;
            colors.normalColor = normal;
            colors.selectedColor = colors.highlightedColor = highlight;
            colors.pressedColor = pressed;
            colors.fadeDuration = .08f;
            item.colors = colors;
        }

        private static void StyleButton(Button button, float x, float y, float w, float h, bool primary)
        {
            Place((RectTransform)button.transform,x,y,w,h);
            Colors(button,primary ? Gold : Plate,primary ? Color.Lerp(Gold,Color.white,.35f) : Track,primary ? Mint : Ink);
            var label = button.GetComponentInChildren<TMP_Text>(true);
            Style(label,12,0,w-24,h,24,primary ? Ink : Color.white,TextAlignmentOptions.Midline);
        }

        private Toggle ExtraToggle(string name, string key, float x, float y, UnityEngine.Events.UnityAction<bool> apply)
        {
            var control = Instantiate(fullscreenToggle,card,false);
            control.name = name;
            control.GetComponentInChildren<LocalizedText>(true).Key = key;
            control.onValueChanged.AddListener(apply);
            ToggleRow(control,x,y);
            return control;
        }

        private static void ToggleRow(Toggle toggle, float x, float y)
        {
            Place((RectTransform)toggle.transform,x,y,Column,64);
            Colors(toggle,Plate,Track,Ink);
            Style(toggle.GetComponentInChildren<TMP_Text>(true),19,0,Column-100,64,25,Color.white);
            var box = toggle.transform.Find("Box").GetComponent<Image>();
            Place(box.rectTransform,Column-86,13,66,38);
            box.color = new Color32(9,18,31,255);
            var check = toggle.graphic.rectTransform;
            Place(check,34,6,26,26);
            toggle.graphic.color = Mint;
            // Keep an explicit left/right position as well as color for the on and off states.
            var existing = box.transform.Find("Off");
            var off = existing != null ? existing.GetComponent<Image>() :
                new GameObject("Off",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            if (existing == null) off.transform.SetParent(box.transform,false);
            off.raycastTarget = false;
            off.color = Mist;
            Place(off.rectTransform,6,6,26,26);
            toggle.toggleTransition = UnityEngine.UI.Toggle.ToggleTransition.None;
        }

        private void RefreshLayout(GameSettingsSnapshot settings)
        {
            if (card == null) return;
            RefreshDisplaySize();
            musicValue.text = $"{Mathf.RoundToInt(settings.MusicVolume*100)}%";
            sfxValue.text = $"{Mathf.RoundToInt(settings.SfxVolume*100)}%";
            sensitivityValue.text = $"{settings.CameraSensitivity:0.00}×";
            musicValue.color = sfxValue.color = settings.MuteAudio ? Mist : Gold;
            mute.SetIsOnWithoutNotify(settings.MuteAudio);
            invert.SetIsOnWithoutNotify(settings.InvertY);
            numbers.SetIsOnWithoutNotify(!settings.HideDamageNumbers);
            fps.SetIsOnWithoutNotify(settings.ShowFps);
            SyncSwitch(mute);
            SyncSwitch(invert);
            SyncSwitch(numbers);
            SyncSwitch(fps);
            SyncSwitch(fullscreenToggle);
            SyncSwitch(cameraShakeToggle);
            SyncSwitch(reducedFlashesToggle);
            SetResetState(false);
        }

        private static void SyncSwitch(Toggle toggle) =>
            toggle.graphic.transform.parent.Find("Off").gameObject.SetActive(!toggle.isOn);

        private void SetResetState(bool armed)
        {
            if (resetLabel == null) return;
            confirmUntil = armed ? Time.unscaledTime+4f : 0f;
            resetLabel.Key = armed ? "settings.confirm" : "settings.defaults";
            footerHint.Key = armed ? "settings.keep" : "settings.auto";
            resetLabel.GetComponent<TMP_Text>().color = armed ? Gold : Color.white;
        }

        private void RequestReset()
        {
            if (confirmUntil <= Time.unscaledTime)
            {
                SetResetState(true);
                return;
            }
            SetResetState(false);
            GameSettings.RestoreDefaults();
        }

        private void ConfigureNavigation()
        {
            // Up and down visit the entire menu. Sliders keep left and right for adjustment.
            Selectable[] order = {keysButton, languageButton, musicSlider, sfxSlider, mute, sensitivitySlider,
                invert, cameraShakeToggle, resolutionButton, fpsLimitButton, graphicsButton, fullscreenToggle, fps, numbers, reducedFlashesToggle,
                reset, backButton};
            for (int i=0; i<order.Length; ++i)
            {
                var node = new Navigation {mode=Navigation.Mode.Explicit};
                node.selectOnUp = order[(i+order.Length-1)%order.Length];
                node.selectOnDown = order[(i+1)%order.Length];
                order[i].navigation = node;
            }
            Across(keysButton,languageButton);
            Across(musicSlider,resolutionButton);
            Across(sfxSlider,fpsLimitButton);
            Across(sfxSlider,graphicsButton);
            Across(mute,fullscreenToggle);
            Across(mute,fps);
            Across(sensitivitySlider,numbers);
            Across(invert,reducedFlashesToggle);
            Across(cameraShakeToggle,reducedFlashesToggle);
            Across(reset,backButton);
        }

        private static void Across(Selectable left, Selectable right)
        {
            if (!(left is Slider))
            {
                var n = left.navigation;
                n.selectOnRight = right;
                left.navigation = n;
            }
            var back = right.navigation;
            if (back.selectOnLeft == null) back.selectOnLeft = left;
            right.navigation = back;
        }
    }
}
