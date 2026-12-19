using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CubeRift
{
    public sealed class MapView : MonoBehaviour
    {
        private RectTransform panel;
        private TMP_FontAsset font;
        private static readonly Color Ink = new Color32(14, 21, 36, 255);
        private static readonly Color Gold = new Color32(255, 195, 83, 255);
        private static readonly Color Muted = new Color32(152, 172, 197, 255);
        private static readonly Color[] Colors =
        {
            new Color32(103, 205, 255, 255), new Color32(255, 123, 102, 255),
            new Color32(101, 229, 179, 255)
        };

        public void Hide()
        {
            if (panel == null) return;
            panel.gameObject.SetActive(false);
            Destroy(panel.gameObject);
            panel = null;
        }

        private RectTransform Box(string name, Vector2 pos, float w, float h, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            var rect = image.rectTransform;
            rect.SetParent(panel, false);
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(w, h);
            image.color = color;
            return rect;
        }

        private void Label(string value, Vector2 pos, float width, float size, Color color)
        {
            var t = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            t.rectTransform.SetParent(panel, false);
            t.rectTransform.anchoredPosition = pos;
            t.rectTransform.sizeDelta = new Vector2(width, size * 1.6f);
            if (font != null) t.font = font;
            t.raycastTarget = false;
            t.alignment = TextAlignmentOptions.Center;
            t.fontStyle = FontStyles.Bold;
            t.enableAutoSizing = true;
            t.fontSizeMin = 13;
            t.fontSizeMax = size;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.color = color;
            t.text = value;
        }

        private static void ActionButton(RectTransform rect, Action action)
        {
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.onClick.AddListener(() => action());
        }

        public void Show(Transform root, LocationMapGraph graph, GameFlow flow, bool choose, Action close)
        {
            Hide();
            bool ru = Localization.CurrentLanguage == Localization.Russian;
            font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF - Fallback");
            if (font == null) font = root.GetComponentInChildren<TMP_Text>(true)?.font;
            var bg = new GameObject("LocationMap", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            panel = bg.rectTransform;
            panel.SetParent(root, false);
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.one;
            panel.offsetMin = panel.offsetMax = Vector2.zero;
            bg.color = new Color32(6, 12, 24, 242);
            var area = Box("Chart", Vector2.zero, 1540, 900, Ink);
            float scale = Mathf.Min(1f, panel.rect.width / 1580f, panel.rect.height / 940f);
            panel = area;
            panel.localScale = Vector3.one * scale;
            Box("Rule", new Vector2(0, 447), 1540, 6, Gold);
            Label($"{flow.DimensionName}   /   {flow.RoomInLocation:00}  ·  {flow.RoomsInLocation:00}", new Vector2(0,371), 800, 28, Gold);
            Label(Localization.T(choose ? "route.title" : "map.title"), new Vector2(0,305), 1180, 52, Color.white);
            var back = Box("CloseMap", new Vector2(650,370), 140, 62, new Color32(42,57,79,255));
            ActionButton(back, close);
            Label("ESC", back.anchoredPosition, 120, 25, Color.white);

            Vector2 Point(LocationMapNode n) => new Vector2(Mathf.Lerp(-615,615,n.Position.x/(flow.RoomsInLocation-1)), 52+n.Position.y*130);
            foreach (var n in graph.Nodes)
                foreach (string id in n.Connections)
                {
                    var dest = graph.GetNode(id);
                    Vector2 a = Point(n), b = Point(dest);
                    bool path = n.Visited && dest.Visited;
                    bool available = choose && n.IsCurrent && (dest.Type != RoomRouteType.Recovery || flow.SanctuaryAvailable);
                    var line = Box("Link", (a+b)/2, (b-a).magnitude, path || available ? 6 : 2,
                        path ? Gold : available ? Colors[(int)dest.Type] : new Color32(51,68,89,255));
                    line.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg);
                    line.GetComponent<Image>().raycastTarget = false;
                }
            foreach (var n in graph.Nodes)
            {
                int i = (int)n.Type;
                var pos = Point(n);
                bool spent = i == 2 && !flow.SanctuaryAvailable && !n.Visited;
                bool active = choose && graph.CurrentNode.CanTravelTo(n) && !spent && !n.IsBoss;
                Color tone = n.IsCurrent || n.Visited ? Gold : spent ? Muted : n.IsBoss ? Colors[1] : Colors[i];
                float side = n.IsCurrent || n.IsBoss ? 76 : 62;
                var diamond = Box(n.Id, pos, side, side, tone);
                diamond.localRotation = Quaternion.Euler(0,0,45);
                if (active) ActionButton(diamond, () => flow.ChooseRoute(i));
                bool filled = active || n.IsCurrent || n.Visited;
                if (!filled)
                {
                    var core = Box("Core",pos,side-6,side-6,Ink);
                    core.localRotation = diamond.localRotation;
                    core.GetComponent<Image>().raycastTarget = false;
                }
                Label(n.IsBoss ? (ru ? "БОСС" : "BOSS") : n == graph.StartNode ? "S" : spent ? "×" : (i+1).ToString(),
                    pos, n.IsBoss ? 70 : 42, n.IsBoss ? 19 : 28, filled ? Ink : tone);
            }
            for (int i=0; i<3; i++)
            {
                int choice = i;
                var type = (RoomRouteType)i;
                bool locked = i==2 && !flow.SanctuaryAvailable;
                Color tone = locked ? Muted : Colors[i];
                float x = (i-1)*476;
                var card = Box("Route"+i,new Vector2(x,-240),450,156,new Color32(28,41,61,255));
                if (choose && !locked) ActionButton(card, () => flow.ChooseRoute(choice));
                Box("Stripe", new Vector2(x,-165),450,6,tone).GetComponent<Image>().raycastTarget = false;
                Label($"{i+1}   {Localization.T(RoomRouteOption.TitleKey(type))}",new Vector2(x,-214),410,30,tone);
                Label(locked ? (ru ? "ЗАРЯД ИСПОЛЬЗОВАН" : "CHARGE SPENT") : Localization.T(RoomRouteOption.RewardKey(type)),
                    new Vector2(x,-269),410,22,Color.white);
            }
            Label(choose ? (ru ? "1 / 2 / 3  —  ВЫБРАТЬ ПУТЬ     ·     ESC  —  КАРТОЧКИ" : "1 / 2 / 3  TO CHOOSE     ·     ESC  FOR ROUTE CARDS")
                : (ru ?  $"ОБЗОР     ·     {PlayControls.Name(PlayKey.Map)} / ESC  —  ЗАКРЫТЬ" : $"OVERVIEW     ·     {PlayControls.Name(PlayKey.Map)} / ESC  TO CLOSE"), new Vector2(0,-384),1400,26,Muted);
            panel = bg.rectTransform;
        }
    }
}
