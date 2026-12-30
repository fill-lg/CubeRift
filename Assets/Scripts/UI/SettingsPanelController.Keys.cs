using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CubeRift
{
    public sealed partial class SettingsPanelController
    {
        private RectTransform keyboardPage;
        private Button keysButton, keysBack, keysDefaults;
        private Button[] keyRows;
        private TMP_Text[] keyNames;
        private TMP_Text keyPrompt;
        private int listening = -1, listenFrame, focusNext = -1;
        private Key pendingSwap;
        private float resetKeysUntil, feedbackUntil;

        internal bool ReadingKey => IsVisible && listening >= 0;

        private void BuildKeyboardPage()
        {
            keysButton = KeyButton(card,"KeyboardButton","keys.section",Right,25,314,63);
            keysButton.onClick.AddListener(() => SwitchPage(true));
            var face = new GameObject("KeyboardBindings",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            keyboardPage = face.rectTransform;
            keyboardPage.SetParent(overlay.transform,false);
            keyboardPage.sizeDelta = card.sizeDelta;
            keyboardPage.anchoredPosition = Vector2.zero;
            face.color = Ink;
            Block(0,0,1440,5,Mint,keyboardPage);
            Block(48,107,1344,2,Track,keyboardPage);
            Block(48,767,1344,2,Track,keyboardPage);
            Note("keys.title",Left,22,650,68,43,Color.white);
            Note("keys.mouse",Right,22,Column,68,24,Mist,TextAlignmentOptions.MidlineRight);
            Heading("keys.movement",Left,121,keyboardPage);
            Heading("keys.gate",Right,121,keyboardPage);
            keyRows = new Button[PlayControls.Count];
            keyNames = new TMP_Text[PlayControls.Count];
            int split = (int)PlayKey.Risk;
            for (int i=0; i<keyRows.Length; i++)
            {
                var action = (PlayKey)i;
                float x = i < split ? Left : Right;
                float y = 172 + 59*(i < split ? i : i-split);
                var row = keyRows[i] = KeyButton(keyboardPage,"Bind"+action,"keys."+action,x,y,Column,51);
                Style(row.GetComponentInChildren<TMP_Text>(true),20,0,Column-192,51,24,Color.white);
                var cap = new GameObject("KeyCap",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                cap.transform.SetParent(row.transform,false);
                Place(cap.rectTransform,Column-153,6,141,39);
                cap.raycastTarget = false;
                cap.color = Ink;
                keyNames[i] = Text("KeyName",0,0,141,39,23,Gold,TextAlignmentOptions.Midline,cap.transform);
                int index = i;
                row.onClick.AddListener(() => Listen(index));
            }
            Note("keys.fixed",Right+20,644,Column-40,51,22,Mist);
            keyPrompt = Text("KeyPrompt",Left,702,1344,55,23,Mist,TextAlignmentOptions.Midline,keyboardPage);
            keysDefaults = KeyButton(keyboardPage,"ResetKeysButton","keys.default",Left,793,369,64);
            keysDefaults.onClick.AddListener(ResetKeys);
            keysBack = KeyButton(keyboardPage,"KeysBackButton","settings.back",1078,793,314,64,true);
            keysBack.onClick.AddListener(Back);
            LinkKeys(split);
            keyboardPage.gameObject.SetActive(false);
        }

        private void Note(string key,float x,float y,float width,float height,float size,Color tint,
            TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            var text = Text(key,x,y,width,height,size,tint,align,keyboardPage);
            text.gameObject.AddComponent<LocalizedText>().Key = key;
        }

        private Button KeyButton(RectTransform parent,string name,string key,float x,float y,float width,float height,
            bool primary = false)
        {
            var button = Instantiate(backButton,parent,false);
            button.name = name;
            button.GetComponentInChildren<LocalizedText>(true).Key = key;
            StyleButton(button,x,y,width,height,primary);
            return button;
        }

        private void LinkKeys(int split)
        {
            for (int i=0;i<keyRows.Length;i++)
            {
                bool left = i < split;
                Selectable footer = left ? keysDefaults : keysBack;
                var nav = new Navigation {mode=Navigation.Mode.Explicit};
                nav.selectOnUp = i == 0 || i == split ? footer : keyRows[i-1];
                nav.selectOnDown = i+1 == split || i+1 == keyRows.Length ? footer : keyRows[i+1];
                if (left) nav.selectOnRight = keyRows[Mathf.Min(i+split,keyRows.Length-1)];
                else nav.selectOnLeft = keyRows[i-split];
                keyRows[i].navigation = nav;
            }
            keysDefaults.navigation = new Navigation {mode=Navigation.Mode.Explicit,
                selectOnUp=keyRows[split-1], selectOnDown=keyRows[0], selectOnRight=keysBack};
            keysBack.navigation = new Navigation {mode=Navigation.Mode.Explicit,
                selectOnUp=keyRows[keyRows.Length-1], selectOnDown=keyRows[split], selectOnLeft=keysDefaults};
        }

        public void Back()
        {
            if (DisplayOpen) BackFromDisplay();
            else if (ReadingKey) FinishListening();
            else if (keyboardPage != null && keyboardPage.gameObject.activeSelf) SwitchPage(false);
            else Hide();
        }

        private void SwitchPage(bool keyboard)
        {
            SetResetState(false);
            listening = focusNext = -1;
            keyboardPage.gameObject.SetActive(keyboard);
            card.gameObject.SetActive(!keyboard);
            if (keyboard) RefreshKeys();
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(keyboard ? keyRows[0].gameObject : keysButton.gameObject);
        }

        private void RefreshKeys()
        {
            resetKeysUntil = feedbackUntil = 0f;
            keysDefaults.GetComponentInChildren<LocalizedText>(true).Key = "keys.default";
            for (int i=0; i<keyNames.Length; ++i)
            {
                keyNames[i].text = PlayControls.Name((PlayKey)i);
                keyNames[i].color = Gold;
            }
            Prompt(Localization.T("keys.info"),Mist);
        }

        private void Prompt(string text,Color color)
        {
            keyPrompt.text = text;
            keyPrompt.color = color;
        }

        private void Listen(int index)
        {
            if (listening == index) { FinishListening(); return; }
            RefreshKeys();
            listening = index;
            pendingSwap = Key.None;
            listenFrame = Time.frameCount;
            focusNext = -1;
            keyNames[index].text = "...";
            keyNames[index].color = Mint;
            Prompt(Localization.T("keys.press",Localization.T("keys."+(PlayKey)index)),Mint);
            // While recording a key, Space and arrows must not also submit or navigate.
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        private void FinishListening()
        {
            focusNext = listening;
            listening = -1;
            RefreshKeys();
        }

        private void LateUpdate()
        {
            if (focusNext < 0 || !IsVisible || EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(keyRows[focusNext].gameObject);
            focusNext = -1;
        }

        private void ReadBinding()
        {
            if ((resetKeysUntil > 0 && Time.unscaledTime >= resetKeysUntil) ||
                (feedbackUntil > 0 && Time.unscaledTime >= feedbackUntil)) RefreshKeys();
            var keyboard = Keyboard.current;
            if (listening < 0 || keyboard == null || Time.frameCount == listenFrame) return;
            foreach (var control in keyboard.allKeys)
            {
                if (!control.wasPressedThisFrame) continue;
                Key key = control.keyCode;
                if (key == Key.Escape) return; // GameFlow routes Escape to Back.
                if (!PlayControls.Allowed(key))
                {
                    pendingSwap = Key.None;
                    Prompt(Localization.T("keys.allowed"),Gold);
                    return;
                }
                int owner = PlayControls.AssignedTo(key);
                if (owner >= 0 && owner != listening && pendingSwap != key)
                {
                    pendingSwap = key;
                    Prompt(Localization.T("keys.swap",PlayControls.Name(key),Localization.T("keys."+(PlayKey)owner)),Gold);
                    return;
                }
                PlayKey action = (PlayKey)listening;
                GameSettings.Assign(action,key);
                FinishListening();
                Prompt(Localization.T("keys.saved",Localization.T("keys."+action),PlayControls.Name(key)),Mint);
                feedbackUntil = Time.unscaledTime+2.2f;
                return;
            }
        }

        private void ResetKeys()
        {
            if (ReadingKey) { FinishListening(); return; }
            if (resetKeysUntil <= Time.unscaledTime)
            {
                feedbackUntil = 0;
                resetKeysUntil = Time.unscaledTime+4f;
                keysDefaults.GetComponentInChildren<LocalizedText>(true).Key = "settings.confirm";
                Prompt(Localization.T("keys.keep"),Gold);
                return;
            }
            GameSettings.RestoreKeys();
            RefreshKeys();
        }
    }
}
