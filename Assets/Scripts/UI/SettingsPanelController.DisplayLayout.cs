using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CubeRift
{
    public sealed partial class SettingsPanelController
    {
        private const int RowsPerColumn = 5, PageSize = RowsPerColumn * 2;
        private sealed class SizeRow
        {
            public Button button;
            public TMP_Text pixels, aspect, tag;
            public Image strip;
        }

        private readonly SizeRow[] sizeRows = new SizeRow[PageSize];
        private RectTransform displayPage, customDialog, previewDialog, countdown;
        private Button resolutionButton, addCustom, applySize, removeSize, previousPage, nextPage, confirmSize;
        private TMP_InputField widthField, heightField;
        private TMP_Text resolutionLabel, displayInfo, pageLabel, chosenLabel, sizeHint;
        private TMP_Text inputHint, previewSize, previewActual, previewTime;

        private RectTransform DisplaySurface(string name, float width, float height)
        {
            var face = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            var box = face.rectTransform;
            box.SetParent(overlay.transform, false);
            box.sizeDelta = new Vector2(width, height);
            box.anchoredPosition = Vector2.zero;
            face.color = Ink;
            Block(0, 0, width, 5, Mint, box);
            box.gameObject.SetActive(false);
            return box;
        }

        private void DisplayCaption(RectTransform parent, string key, float x, float y, float w, float h,
            float size, Color tint, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            Text(key, x, y, w, h, size, tint, align, parent).gameObject.AddComponent<LocalizedText>().Key = key;
        }

        private Button DisplayButton(RectTransform parent, string name, string key, float x, float y, float w,
            UnityEngine.Events.UnityAction click, bool primary = false)
        {
            var button = KeyButton(parent, name, key, x, y, w, 64, primary);
            button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
            button.onClick.AddListener(click);
            return button;
        }

        private void BuildDisplayPage()
        {
            DisplayCaption(card, "display.resolution", Right+19, 177, 308, 64, 26, Color.white);
            resolutionButton = DisplayButton(card, "ResolutionButton", "", Right+334, 177, 316, OpenDisplayPage);
            resolutionLabel = resolutionButton.GetComponentInChildren<TMP_Text>(true);
            Style(resolutionLabel, 15, 0, 249, 64, 25, Gold, TextAlignmentOptions.Midline);
            Text("Arrow", 262, 0, 42, 64, 27, Mint, TextAlignmentOptions.Midline, resolutionButton.transform).text = ">";

            var page = displayPage = DisplaySurface("DisplayModes", 1440, 884);
            Block(48, 36, 57, 37, Mint, page);
            Block(53, 41, 47, 27, Ink, page);
            Block(72, 73, 9, 8, Mint, page);
            Block(61, 81, 31, 4, Mint, page);
            DisplayCaption(page, "display.title", 132, 22, 735, 68, 42, Color.white);
            addCustom = DisplayButton(page, "CustomResolutionButton", "display.add", 902, 25, 490, OpenCustom);
            Block(48, 107, 1344, 2, Track, page);
            Heading("display.supported", Left, 130, page);
            displayInfo = Text("ActualDisplay", 675, 125, 717, 47, 24, Mist, TextAlignmentOptions.MidlineRight, page);
            for (int i = 0; i < PageSize; ++i)
            {
                float x = i < RowsPerColumn ? Left : Right;
                float y = 189 + i % RowsPerColumn * 86;
                var row = sizeRows[i] = new SizeRow();
                row.button = KeyButton(page, "ResolutionRow"+i, "", x, y, Column, 74);
                row.button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
                int index = i;
                row.button.onClick.AddListener(() => SelectSize(index));
                var parent = row.button.transform;
                row.pixels = row.button.GetComponentInChildren<TMP_Text>(true);
                Style(row.pixels, 26, 0, 255, 74, 30, Color.white);
                row.aspect = Text("Aspect", 283, 0, 133, 74, 23, Mist, TextAlignmentOptions.Midline, parent);
                row.tag = Text("Source", 426, 0, 198, 74, 22, Mist, TextAlignmentOptions.MidlineRight, parent);
                row.strip = new GameObject("Selection",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                row.strip.transform.SetParent(parent,false);
                row.strip.raycastTarget = false;
                row.strip.color = Mint;
                Place(row.strip.rectTransform,0,0,6,74);
            }
            previousPage = DisplayButton(page,"PreviousResolutions","",Left,634,100,()=>TurnPage(-1));
            nextPage = DisplayButton(page,"NextResolutions","",322,634,100,()=>TurnPage(1));
            previousPage.GetComponentInChildren<TMP_Text>(true).text = "<";
            nextPage.GetComponentInChildren<TMP_Text>(true).text = ">";
            pageLabel = Text("Page",149,634,172,64,24,Mist,TextAlignmentOptions.Midline,page);
            removeSize = DisplayButton(page,"RemoveResolutionButton","display.delete",1012,634,380,RemoveSelected);
            sizeHint = Text("SizeHint",Left,709,1344,45,22,Mist,TextAlignmentOptions.Midline,page);
            Block(48,767,1344,2,Track,page);
            DisplayButton(page,"ResolutionBackButton","settings.back",Left,793,314,CloseDisplayPage);
            chosenLabel = Text("SelectedSize",374,793,692,64,25,Gold,TextAlignmentOptions.Midline,page);
            applySize = DisplayButton(page,"ApplyResolutionButton","display.apply",1078,793,314,PreviewSize,true);
            BuildSizeDialogs();
        }

        private void BuildSizeDialogs()
        {
            var edit = customDialog = DisplaySurface("CustomResolution", 940, 468);
            DisplayCaption(edit,"display.custom_title",48,27,844,63,38,Color.white);
            Block(48,106,844,2,Track,edit);
            widthField = SizeInput(edit,"ResolutionWidth","display.width",48);
            heightField = SizeInput(edit,"ResolutionHeight","display.height",501);
            Text("Times",439,174,62,80,30,Mint,TextAlignmentOptions.Midline,edit).text = "×";
            inputHint = Text("InputHint",48,266,844,92,24,Mist,TextAlignmentOptions.Midline,edit);
            inputHint.textWrappingMode = TextWrappingModes.Normal;
            DisplayButton(edit,"CancelSizeButton","display.cancel",48,370,391,CloseCustom);
            DisplayButton(edit,"AddSizeButton","display.create",501,370,391,AddSize,true);

            var popup = previewDialog = DisplaySurface("ResolutionPreview", 940, 468);
            DisplayCaption(popup,"display.confirm",48,25,844,63,38,Color.white,TextAlignmentOptions.Midline);
            previewSize = Text("SizeChange",48,108,844,65,41,Gold,TextAlignmentOptions.Midline,popup);
            previewActual = Text("RealSize",48,178,844,45,24,Mist,TextAlignmentOptions.Midline,popup);
            previewTime = Text("TimeLeft",48,241,844,52,25,Color.white,TextAlignmentOptions.Midline,popup);
            Block(48,312,844,8,Track,popup);
            var bar = new GameObject("TimeBar",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            bar.transform.SetParent(popup,false);
            bar.raycastTarget = false;
            bar.color = Mint;
            countdown = bar.rectTransform;
            Place(countdown,48,312,844,8);
            DisplayButton(popup,"RevertSizeButton","display.revert",48,370,391,()=>FinishPreview(false));
            confirmSize = DisplayButton(popup,"KeepSizeButton","display.keep",501,370,391,()=>FinishPreview(true),true);
        }

        private TMP_InputField SizeInput(RectTransform parent, string name, string label, float x)
        {
            DisplayCaption(parent,label,x,124,391,44,23,Mist);
            var surface = new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            surface.transform.SetParent(parent,false);
            Place(surface.rectTransform,x,174,391,80);
            var viewport = new GameObject("TextArea",typeof(RectTransform),typeof(RectMask2D)).GetComponent<RectTransform>();
            viewport.SetParent(surface.transform,false);
            Place(viewport,12,0,367,80);
            var digits = Text("Digits",0,0,367,80,35,Color.white,TextAlignmentOptions.Midline,viewport);
            digits.enableAutoSizing = false;
            digits.fontSize = 35;
            digits.richText = false;
            var input = surface.gameObject.AddComponent<TMP_InputField>();
            input.targetGraphic = surface;
            input.textViewport = viewport;
            input.textComponent = digits;
            input.contentType = TMP_InputField.ContentType.IntegerNumber;
            input.characterLimit = 5;
            input.onValidateInput = (text,index,ch) => ch >= '0' && ch <= '9' ? ch : '\0';
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.onFocusSelectAll = true;
            input.customCaretColor = true;
            input.caretColor = Gold;
            input.caretWidth = 3;
            input.selectionColor = new Color(.15f,.7f,.63f,.55f);
            input.onValueChanged.AddListener(_ => ResetInputHint());
            Colors(input,Plate,Track,Track);
            return input;
        }
    }
}
