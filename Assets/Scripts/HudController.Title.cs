using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CubeRift
{
    public sealed partial class HudController
    {
        private TMP_Text titleStats, primaryName, primaryTime, secondaryTime, skillSummary, rankProgress, rotationHint;
        private RectTransform menuLeft, menuRight, controls;
        private GameObject previewLight;
        private Texture2D shade, wordmark;
        private Sprite shadeSprite, logoSprite;
        private bool turning;
        private float angle, lastPointer, previewTime;
        private Vector2 lastCanvasSize;

        private static void MenuButton(Button button,float x,float y,float width,float height,float size)
        {
            Place((RectTransform)button.transform,x,y,width,height);
            var text = button.GetComponentInChildren<TMP_Text>(true);
            Style(text,7,0,width-14,height,size,Color.white,TextAlignmentOptions.Center);
            var face = button.targetGraphic as Image;
            if (face != null) { face.sprite = null; face.color = Color.white; }
        }

        private void BuildTitle()
        {
            var root = titleScreen.transform;
            menuLeft = (RectTransform)root.Find("TitleCard");
            menuRight = (RectTransform)root.Find("ClassCard");
            var shadeImage = root.Find("TitleShade").GetComponent<Image>();
            shade = new Texture2D(128,64,TextureFormat.RGBA32,false) { wrapMode = TextureWrapMode.Clamp };
            for (int y=0;y<64;y++)
            for (int x=0;x<128;x++)
            {
                float u=x/127f;
                float bottom=1f-Mathf.SmoothStep(0,1,y/18f);
                float left=1f-Mathf.SmoothStep(0,1,(u-.13f)/.28f);
                float right=Mathf.SmoothStep(0,1,(u-.57f)/.34f);
                float opacity=.04f+.88f*left+.70f*right;
                shade.SetPixel(x,y,new Color(.022f,.051f,.108f,Mathf.Lerp(opacity,.91f,bottom)));
            }
            shade.Apply(false,true);
            shadeSprite = Sprite.Create(shade,new Rect(0,0,128,64),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            shadeImage.sprite = shadeSprite;
            shadeImage.type = Image.Type.Simple;
            shadeImage.color = Color.white;
            shadeImage.raycastTarget = false;
            menuLeft.GetComponent<Image>().enabled = false;
            var panel = menuRight.GetComponent<Image>();
            panel.sprite = null;
            panel.color = Ink;
            menuLeft.anchorMin = menuLeft.anchorMax = menuLeft.pivot = new Vector2(0,.5f);
            menuRight.anchorMin = menuRight.anchorMax = menuRight.pivot = new Vector2(1,.5f);
            menuLeft.sizeDelta = new Vector2(428,754);
            menuRight.sizeDelta = new Vector2(628,754);
            menuLeft.anchoredPosition = new Vector2(78,22);
            menuRight.anchoredPosition = new Vector2(-60,22);

            menuLeft.Find("GameName").gameObject.SetActive(false);
            Style(menuLeft.Find("Eyebrow").GetComponent<TMP_Text>(),4,36,416,42,23,Mint);
            BuildLogo();
            Style(menuLeft.Find("Tagline").GetComponent<TMP_Text>(),4,364,420,82,29,Color.white);
            MenuButton(startButton,0,continueButton != null ? 470 : 518,418,80,29);
            startButton.GetComponentInChildren<TMP_Text>(true).color = Slate;
            if (continueButton != null)
            {
                MenuButton(continueButton,0,562,418,72,26);
                continueButton.GetComponentInChildren<TMP_Text>(true).color = Slate;
                var scheme = continueButton.colors;
                scheme.normalColor = Mint;
                scheme.highlightedColor = scheme.selectedColor = Color.Lerp(Mint,Color.white,.33f);
                continueButton.colors = scheme;
            }
            float buttonY = continueButton != null ? 649 : 616;
            var settings = menuLeft.Find("TitleSettingsButton");
            if (settings != null) MenuButton(settings.GetComponent<Button>(),0,buttonY,239,60,21);
            MenuButton(quitButton,253,buttonY,165,60,21);

            Panel(menuRight,"Crown",0,0,628,5,Mint);
            Style(menuRight.Find("ClassTitle").GetComponent<TMP_Text>(),34,26,280,47,28,Color.white);
            Button[] tabs = {warriorButton,archerButton,mageButton};
            for (int i=0; i<tabs.Length; ++i)
            {
                var tab = tabs[i];
                MenuButton(tab,34+191*i,89,178,118,22);
                var icon = Panel(tab.transform,"Icon",55,9,68,68,Color.white);
                icon.sprite = portraits[i];
                Place(tab.GetComponentInChildren<TMP_Text>(true).rectTransform,5,79,168,34);
            }
            heroDetails = new GameObject("HeroDetails",typeof(RectTransform)).GetComponent<RectTransform>();
            heroDetails.SetParent(menuRight,false);
            Place(heroDetails,0,0,628,754);
            classDescription.transform.SetParent(heroDetails,false);
            classMetaText.transform.SetParent(heroDetails,false);
            classMetaFill.transform.parent.SetParent(heroDetails,false);
            secondaryDefaultButton.transform.SetParent(heroDetails,false);
            secondaryAlternateButton.transform.SetParent(heroDetails,false);
            menuRight.Find("ClassHint").SetParent(heroDetails,false);
            titleStats = Label(heroDetails,"Stats",34,219,560,39,23,Gold);
            Style(classDescription,34,263,560,63,23,Color.white);
            classDescription.textWrappingMode = TextWrappingModes.Normal;
            primaryName = Label(heroDetails,"Primary",34,328,460,38,22,Mint);
            primaryTime = Label(heroDetails,"PrimaryTime",490,328,104,38,21,Mist,TextAlignmentOptions.MidlineRight);
            Panel(heroDetails,"SkillRule",34,382,560,2,Track);
            Style(heroDetails.Find("ClassHint").GetComponent<TMP_Text>(),34,397,466,36,22,Mint);
            secondaryTime = Label(heroDetails,"SecondaryTime",490,397,104,36,21,Mist,TextAlignmentOptions.MidlineRight);
            MenuButton(secondaryDefaultButton,34,449,273,58,21);
            MenuButton(secondaryAlternateButton,321,449,273,58,21);
            skillSummary = Label(heroDetails,"Description",34,517,560,59,22,Color.white);
            skillSummary.textWrappingMode = TextWrappingModes.Normal;
            Panel(heroDetails,"MetaRule",34,591,560,2,Track);
            rankProgress = Label(heroDetails,"Progress",34,605,240,32,21,Gold);
            BuildRankPips(heroDetails,299,612);
            rankXp = Label(heroDetails,"RankXp",429,605,165,32,20,Mist,TextAlignmentOptions.MidlineRight);
            Bar(classMetaFill,34,646,560,7,Gold);
            rankGoal = Label(heroDetails,"RankGoal",34,663,560,33,20,Mint);
            Style(classMetaText,34,696,560,33,20,Color.white);
            root.Find("ControlsPlate").gameObject.SetActive(false);
            controls = (RectTransform)root.Find("Controls");
            var controlsLabel = controls.GetComponent<TMP_Text>();
            Style(controlsLabel,0,0,1490,71,20,new Color32(212,226,240,255),TextAlignmentOptions.Center);
            controls.anchorMin = controls.anchorMax = controls.pivot = new Vector2(.5f,0);
            controls.anchoredPosition = new Vector2(0,10);
            rotationHint = Label(root,"Rotate",0,0,438,44,21,Color.white,TextAlignmentOptions.Center);
            var hintRect = rotationHint.rectTransform;
            hintRect.anchorMin = hintRect.anchorMax = new Vector2(.446f,.143f);
            hintRect.pivot = new Vector2(.5f,.5f);
            hintRect.anchoredPosition = Vector2.zero;
            BuildWardrobe();
            FitTitle();
        }

        private void FitTitle()
        {
            Vector2 size = ((RectTransform)titleScreen.transform).rect.size;
            if (size == lastCanvasSize || size.x < 1 || size.y < 1) return;
            lastCanvasSize = size;
            flow?.FitTitleCamera();
            float scale = Mathf.Min(1f,Mathf.Min(size.x/1900f,size.y/986f));
            menuLeft.localScale = menuRight.localScale = Vector3.one * scale;
            controls.sizeDelta = new Vector2(Mathf.Min(1560,size.x-96f),71);
            rotationHint.rectTransform.localScale = Vector3.one*scale;
        }

        private void RefreshTitleClass(HeroClass hero)
        {
            string key = hero.ToString().ToLowerInvariant();
            bool ru = Localization.CurrentLanguage == Localization.Russian;
            string seconds = ru ? " с" : " s";
            titleStats.text = Localization.T("menu.stats", Mathf.RoundToInt(warrior.MaximumHealth),
                warrior.AttackDamage.ToString("0.#"),warrior.MoveSpeed.ToString("0.##"));
            classDescription.text = Localization.T("menu.role."+key);
            primaryName.text = (ru ? "ПКМ    " : "RMB    ") + AbilityName(hero,false);
            primaryTime.text = warrior.AbilityCooldownDuration.ToString("0.#") + seconds;
            secondaryTime.text = warrior.SecondaryAbilityCooldownDuration.ToString("0.#") + seconds;
            skillSummary.text = Localization.T("menu.skill."+key+(warrior.SecondaryAbilityVariant==0?"":"_alt"));
            rotationHint.text = "<   " + Localization.T("menu.rotate") + "   >";
        }

        // Only the title camera looks at this presentation pose. StartGame
        // restores facing, while Continue loads the actual checkpoint scene.
        private void ShowPreview(bool show)
        {
            turning = false;
            if (show && previewLight == null)
            {
                previewLight = new GameObject("HeroKeyLight");
                previewLight.transform.SetParent(transform,false);
                var light = previewLight.AddComponent<Light>();
                light.type = LightType.Point;
                light.shadows = LightShadows.None;
                light.color = new Color(.87f,.95f,1f);
                light.range = 5.4f;
                light.intensity = 4.3f;
                light.transform.position = warrior.transform.position + new Vector3(-1.35f,2.38f,2.33f);
            }
            if (previewLight != null) previewLight.SetActive(show);
            if (show) UpdatePreview();
        }

        private void UpdatePreview()
        {
            FitTitle();
            var mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 pos = mouse.position.ReadValue();
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    turning = !RectTransformUtility.RectangleContainsScreenPoint(menuLeft,pos) &&
                        !RectTransformUtility.RectangleContainsScreenPoint(menuRight,pos) &&
                        pos.y > .10f*Screen.height && pos.y < .91f*Screen.height;
                    lastPointer = pos.x;
                }
                if (!mouse.leftButton.isPressed) turning = false;
                if (turning)
                {
                    angle = Mathf.Repeat(angle + (lastPointer-pos.x)*620f/Mathf.Max(1f,Screen.height),360f);
                    lastPointer = pos.x;
                }
            }
            if (!turning) previewTime += Time.unscaledDeltaTime;
            warrior.transform.rotation = Quaternion.Euler(0,angle+Mathf.Sin(previewTime*.48f)*7.5f,0);
        }

        private void ReleaseTitle()
        {
            if (logoSprite != null) Destroy(logoSprite);
            if (shadeSprite != null) Destroy(shadeSprite);
            if (wordmark != null) Destroy(wordmark);
            if (shade != null) Destroy(shade);
            if (previewLight != null) Destroy(previewLight);
        }

        private void BuildLogo()
        {
            // Each square of the glyphs has a lit upper edge and a stepped shadow.
            string[] glyphs =
            {
                ".#####. ##...## ######. #######",
                "####### ##...## ####### #######",
                "##...## ##...## ##...## ##.....",
                "##..... ##...## ######. ######.",
                "##..... ##...## ######. ######.",
                "##...## ##...## ##...## ##.....",
                "####### ####### ####### #######",
                ".#####. .#####. ######. #######",
                "....... ....... ....... .......",
                "....... ....... ....... .......",
                "######. ####### ####### #######",
                "####### ####### ####### #######",
                "##...## ..###.. ##..... ..###..",
                "####### ..###.. ######. ..###..",
                "######. ..###.. ######. ..###..",
                "##.##.. ..###.. ##..... ..###..",
                "##..##. ####### ##..... ..###..",
                "##...## ####### ##..... ..###.."
            };
            const int size=4, width=128, height=80;
            wordmark = new Texture2D(width,height,TextureFormat.RGBA32,false)
            {
                filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp
            };
            wordmark.SetPixels32(new Color32[width*height]);
            for (int layer=2; layer>=0; --layer)
            for (int y=0; y<glyphs.Length; ++y)
            for (int x=0; x<glyphs[y].Length; ++x)
            {
                if (glyphs[y][x]!='#') continue;
                bool top = y==0 || glyphs[y-1][x]!='#';
                bool ice = y<9;
                Color face = ice ? Color.Lerp(Color.white,new Color32(167,212,230,255),y/9f) :
                    Color.Lerp(new Color32(255,222,130,255),new Color32(255,157,60,255),(y-10)/8f);
                Color tint = layer==0 ? face : layer==2 ? new Color32(9,18,38,255) :
                    ice ? new Color32(59,104,144,255) : new Color32(162,71,42,255);
                for (int v=0;v<size;v++)
                for (int u=0;u<size;u++)
                    wordmark.SetPixel(x*size+u+layer, height-1-y*size-v-layer*3,
                        layer==0 && v==0 && top ? Color.Lerp(tint,Color.white,.68f) : tint);
            }
            wordmark.Apply(false,true);
            logoSprite = Sprite.Create(wordmark,new Rect(0,0,width,height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            Panel(menuLeft,"CubeRift",0,89,416,260,Color.white).sprite=logoSprite;
        }
    }
}
