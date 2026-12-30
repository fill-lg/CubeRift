using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CubeRift
{
    public sealed partial class HudController
    {
        private const int WardrobeSize = HeroMetaProgression.OutfitCount + 1;
        private RectTransform wardrobe, heroDetails;
        private Button heroTab, shopTab, wear;
        private TMP_Text heroTitle, shopTitle, purse, previewNote, actionTitle;
        private Image heroLine, shopLine;
        private readonly Button[] cards = new Button[WardrobeSize];
        private readonly Image[] selectionMarks = new Image[WardrobeSize];
        private readonly RawImage[] photos = new RawImage[WardrobeSize];
        private readonly TMP_Text[] modelNames = new TMP_Text[WardrobeSize], costs = new TMP_Text[WardrobeSize];
        private int fitting;
        private bool Fitting => wardrobe != null && wardrobe.gameObject.activeSelf;

        private static Button ClothButton(Transform parent, string name, float x, float y, float w, float h,
            UnityEngine.Events.UnityAction click)
        {
            var bg = Panel(parent,name,x,y,w,h,Color.white);
            bg.raycastTarget = true;
            var button = bg.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.onClick.AddListener(click);
            return button;
        }

        private static void ClothColors(Button button, Color idle, Color highlight)
        {
            var colors = button.colors;
            colors.normalColor = idle;
            colors.highlightedColor = colors.selectedColor = highlight;
            colors.pressedColor = Color.Lerp(idle,Color.black,.2f);
            colors.disabledColor = Slate;
            colors.fadeDuration = .07f;
            button.colors = colors;
        }

        private static void Spark(Transform parent, float x, float y, float scale)
        {
            Glyph(parent,x,y,scale,Violet, "....+....","...+#+...","...+#+...","..+###+..",
                "++#####++","..+###+..","...+#+...","...+#+...","....+....");
        }

        private void BuildWardrobe()
        {
            menuRight.Find("ClassTitle").gameObject.SetActive(false);
            heroTab = ClothButton(menuRight,"HeroesTab",34,20,196,56,() => SetWardrobe(false));
            heroTitle = Label(heroTab.transform,"Title",4,0,188,54,22,Color.white,TextAlignmentOptions.Center);
            heroLine = Panel(heroTab.transform,"Active",0,52,196,4,Mint);
            shopTab = ClothButton(menuRight,"WardrobeButton",238,20,216,56,() => SetWardrobe(true));
            shopTitle = Label(shopTab.transform,"Title",4,0,208,54,22,Color.white,TextAlignmentOptions.Center);
            shopLine = Panel(shopTab.transform,"Active",0,52,216,4,Mint);
            var walletPanel = Panel(menuRight,"Sparks",462,20,132,56,Slate);
            Spark(walletPanel.transform,25,28,3.8f);
            purse = Label(walletPanel.transform,"Balance",45,0,80,56,23,Violet,TextAlignmentOptions.Center);
            purse.fontSizeMin = 12;

            var body = Panel(menuRight,"Wardrobe",0,214,628,584,new Color32(14,24,41,255));
            body.raycastTarget = true;
            wardrobe = body.rectTransform;
            previewNote = Label(wardrobe,"Tip",34,2,560,39,18,Mist,TextAlignmentOptions.Center);
            var atlas = Resources.Load<Texture2D>("OutfitPortraits");
            for (int i=0; i<WardrobeSize; ++i)
            {
                int id = i;
                var tile = cards[i] = ClothButton(wardrobe,"Outfit"+i,34+i%3*190,45+i/3*218,180,208,() => TryOn(id));
                selectionMarks[i] = Panel(tile.transform,"Selection",0,0,180,4,Mint);
                var image = photos[i] = new GameObject("Portrait",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
                image.transform.SetParent(tile.transform,false);
                image.raycastTarget = false;
                image.texture = atlas;
                Place(image.rectTransform,20,3,140,126);
                modelNames[i] = Label(tile.transform,"Name",5,127,170,49,19,Color.white,TextAlignmentOptions.Center);
                modelNames[i].textWrappingMode = TextWrappingModes.Normal;
                modelNames[i].fontSizeMin = 16;
                costs[i] = Label(tile.transform,"Cost",5,176,170,26,19,Violet,TextAlignmentOptions.Center);
            }
            wear = ClothButton(wardrobe,"WearOutfit",34,485,560,68,PurchaseOrWear);
            actionTitle = Label(wear.transform,"Action",10,0,540,68,22,Slate,TextAlignmentOptions.Center);
            wardrobe.gameObject.SetActive(false);
        }

        private void SetWardrobe(bool open)
        {
            if (Fitting == open) return;
            wardrobe.gameObject.SetActive(open);
            heroDetails.gameObject.SetActive(!open);
            if (flow.State != GameState.Title) return;
            TryOn(HeroMetaProgression.Equipped(warrior.Class));
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(open ? cards[fitting].gameObject : heroTab.gameObject);
        }

        private void WardrobeInput(Keyboard keys)
        {
            if (keys.cKey.wasPressedThisFrame) SetWardrobe(!Fitting);
            if (!Fitting) return;
            if (keys.escapeKey.wasPressedThisFrame) { SetWardrobe(false); return; }
            int delta = keys.aKey.wasPressedThisFrame ? -1 : keys.dKey.wasPressedThisFrame ? 1 : 0;
            if (delta != 0) TryOn((fitting+WardrobeSize+delta)%WardrobeSize);
            var events = EventSystem.current;
            if (events == null) return;
            if (delta != 0) events.SetSelectedGameObject(cards[fitting].gameObject);
            if (keys.tabKey.wasPressedThisFrame)
                events.SetSelectedGameObject(wear.interactable && events.currentSelectedGameObject != wear.gameObject
                    ? wear.gameObject : cards[fitting].gameObject);
        }

        private void TryOn(int id)
        {
            fitting = id;
            warrior.PreviewOutfit(id);
            RefreshWardrobe();
        }

        private void PurchaseOrWear()
        {
            if (!Fitting || flow.State != GameState.Title || SettingsOwnInput) return;
            var hero = warrior.Class;
            var result = HeroMetaProgression.Wear(hero,fitting,!HeroMetaProgression.Owned(hero,fitting));
            RefreshWardrobe();
            if (result == OutfitResult.Unavailable)
                previewNote.text = Localization.CurrentLanguage == Localization.Russian ?
                    "ПРОФИЛЬ НЕДОСТУПЕН. ИСКРЫ СОХРАНЕНЫ" : "CAN'T SAVE PROFILE. NO SPARKS SPENT";
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(cards[fitting].gameObject);
        }

        private void RefreshWardrobe()
        {
            bool ru = Localization.CurrentLanguage == Localization.Russian;
            var hero = warrior.Class;
            int balance = HeroMetaProgression.Sparks;
            int equipped = HeroMetaProgression.Equipped(hero);
            heroTitle.text = Fitting ? (ru ? "ГЕРОИ  [Esc]" : "HEROES  [Esc]") : (ru ? "ГЕРОИ" : "HEROES");
            shopTitle.text = ru ? "МАГАЗИН  [C]" : "SHOP  [C]";
            heroLine.enabled = !Fitting;
            shopLine.enabled = Fitting;
            heroTitle.color = Fitting ? Color.white : Mint;
            shopTitle.color = Fitting ? Mint : Color.white;
            ClothColors(heroTab,Fitting ? Slate : Track,Track);
            ClothColors(shopTab,Fitting ? Track : Slate,Track);
            purse.text = balance.ToString();
            if (!Fitting)
            {
                rotationHint.text = "<   " + Localization.T("menu.rotate") + "   >";
                return;
            }
            previewNote.text = ru ? "ИСКРЫ РАЗЛОМА ЗА ПОБЕДЫ НАД БОССАМИ" : "EARN RIFT SPARKS BY DEFEATING BOSSES";
            rotationHint.text = ru ? "A / D    ПРИМЕРКА     ·     МЫШЬ    ПОВОРОТ" : "A / D    PREVIEW     ·     DRAG TO TURN";
            for (int i=0; i<WardrobeSize; ++i)
            {
                // One atlas, with each row baked from the actual playable character.
                photos[i].uvRect = new Rect(i/(float)WardrobeSize,(2-(int)hero)/3f,1f/WardrobeSize,1f/3f);
                bool owned = HeroMetaProgression.Owned(hero,i);
                bool selected = i == fitting;
                selectionMarks[i].enabled = selected;
                ClothColors(cards[i],selected ? new Color32(38,73,91,255) : Slate,
                    selected ? new Color32(47,89,108,255) : Track);
                modelNames[i].text = HeroOutfits.Name(hero,i).ToUpperInvariant();
                modelNames[i].color = selected ? Mint : Color.white;
                costs[i].color = i==equipped ? Mint : owned ? Mist : Violet;
                costs[i].text = i==equipped ? (ru ? "НАДЕТО" : "EQUIPPED") :
                    i==0 ? (ru ? "БЕСПЛАТНО" : "FREE") :
                    owned ? (ru ? "КУПЛЕНО" : "OWNED") : Cost(HeroMetaProgression.OutfitPrice(i),ru);
            }

            int price = HeroMetaProgression.OutfitPrice(fitting);
            bool mine = HeroMetaProgression.Owned(hero,fitting);
            bool equippedNow = fitting == equipped;
            wear.interactable = !equippedNow && (mine || price <= balance);
            ClothColors(wear,mine ? Mint : Gold,Color.Lerp(mine ? Mint : Gold,Color.white,.23f));
            actionTitle.color = wear.interactable ? Slate : equippedNow ? Mint : Mist;
            actionTitle.text = equippedNow ? (ru ? "НАДЕТО" : "EQUIPPED") :
                mine ? (ru ? "НАДЕТЬ" : "EQUIP") :
                price > balance ? (ru ? $"НЕ ХВАТАЕТ ИСКР     ·     {price-balance}" : $"NEED {price-balance} MORE SPARKS") :
                (ru ? "КУПИТЬ И НАДЕТЬ     ·     " : "BUY AND EQUIP     ·     ") + Cost(price,ru);
            if (wear.interactable) actionTitle.text += "     [Tab + Enter]";
            if (RunSaveSystem.IsQaIsolated)
                Debug.Log($"WARDROBE hero={hero} preview={fitting} worn={equipped} cost={price} balance={balance} available={wear.interactable}");
        }

        private static string Cost(int price, bool ru) => ru ? $"{price} ИСКР" : $"{price} SPARKS";
    }
}
