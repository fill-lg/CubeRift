using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CubeRift
{
    public sealed partial class HudController
    {
        private static readonly Color Violet = new Color32(205,154,255,255);
        private static readonly Color Slate = new Color32(27,42,63,255);
        private static readonly Color Mist = new Color32(168,189,213,255);
        private static readonly Color Coral = new Color32(255,132,100,255);
        private Image riskPanel;
        private TMP_Text riskHeader, riskCost, riskPrize, riskToggle;

        private TMP_Text Label(Transform parent, string name, float x, float y, float w, float h,
            float size, Color tint, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            var text = Caption(parent,name);
            Style(text,x,y,w,h,size,tint,align);
            return text;
        }

        private void BuildRiskPanel()
        {
            riskPanel = Panel(hudScreen.transform,"Instability",0,0,466,160,Ink);
            var box = riskPanel.rectTransform;
            box.anchorMin = box.anchorMax = box.pivot = Vector2.one;
            box.anchoredPosition = new Vector2(-28,-28);
            var stripe = Panel(box,"Edge",0,0,5,160,Violet);
            stripe.rectTransform.anchorMin = Vector2.zero;
            stripe.rectTransform.sizeDelta = new Vector2(5,0);
            Panel(box,"Seal",47,13,28,28,Violet).rectTransform.localRotation = Quaternion.Euler(0,0,-45);
            Panel(box,"Eye",47,24,12,12,Slate).rectTransform.localRotation = Quaternion.Euler(0,0,-45);
            riskHeader = Label(box,"Title",84,14,366,36,23,Violet);
            riskCost = Label(box,"Risk",24,58,420,28,20,Color.white);
            riskPrize = Label(box,"Reward",24,88,420,28,20,Gold);
            riskToggle = Label(box,"Switch",24,122,420,28,19,Mint);
            riskPanel.gameObject.SetActive(false);
        }

        private void RefreshRisk(bool ru)
        {
            bool active = flow.RiskActive;
            bool visible = flow.CanChooseRisk || active;
            riskPanel.gameObject.SetActive(visible);
            if (!visible) return;
            float width = active ? 354 : 448;
            riskPanel.rectTransform.sizeDelta = new Vector2(width, active ? 99 : 164);
            riskHeader.rectTransform.sizeDelta = new Vector2(width-98,36);
            riskCost.rectTransform.sizeDelta = new Vector2(width-42,28);
            riskHeader.text = active || flow.RiskQueued
                ? (ru ? "РАЗЛОМ НЕСТАБИЛЕН" : "RIFT UNSTABLE")
                : (ru ? "РИСК В СЛЕДУЮЩЕМ БОЮ" : "OPTIONAL RIFT RISK");
            string damage = $"+{RunRecord.RiskDamagePercent}%";
            string cost = ru ? $"Урон врагов  {damage}" : $"Enemy damage  {damage}";
            string bonus = ru ? $"+{RunRecord.RiskGold} зол." : $"+{RunRecord.RiskGold} gold";
            riskCost.text = active ? $"{cost}    <color=#FFCA69>{bonus}</color>" : cost;
            riskPrize.enabled = !active;
            riskPrize.text = ru ? $"За зачистку комнаты  +{RunRecord.RiskGold} золотых" : $"For clearing the next room  +{RunRecord.RiskGold} gold";
            riskToggle.enabled = !active;
            riskToggle.text = flow.RiskQueued
                ? (ru ? $"[{PlayControls.Name(PlayKey.Risk)}] Отменить до перехода" : $"[{PlayControls.Name(PlayKey.Risk)}] Cancel before leaving")
                : (ru ? $"[{PlayControls.Name(PlayKey.Risk)}] Принять риск" : $"[{PlayControls.Name(PlayKey.Risk)}] Accept risk");
        }

        private RectTransform report;
        private TMP_Text locationLabel, relicHeading, playerRank, recordNote;
        private readonly TMP_Text[] metricLabels = new TMP_Text[8], metricValues = new TMP_Text[8];
        private readonly TMP_Text[] relicNames = new TMP_Text[BossRelicCatalog.AllIds.Count];
        private readonly CanvasGroup[] relicTiles = new CanvasGroup[BossRelicCatalog.AllIds.Count];
        private Image resultStripe;
        private static readonly string[] MetricRu = { "ГЛУБИНА", "ВРЕМЯ", "БОССЫ", "ЛУЧШИЙ КРИТ",
            "ПОБЕЖДЕНО ВРАГОВ", "УДАРЫ", "НЕСТАБИЛЬНЫЕ КОМНАТЫ", "МЕТА-ОПЫТ" };
        private static readonly string[] MetricEn = { "DEPTH", "TIME", "BOSSES", "BEST CRIT",
            "FOES DEFEATED", "STRIKES", "UNSTABLE ROOMS", "META XP" };

        // Merge horizontal pixels into rectangles. These small icons use the existing UI material.
        private static void Glyph(Transform parent, float centerX, float centerY, float pixel, Color color,
            params string[] mask)
        {
            for (int row=0; row<mask.Length; row++)
            {
                string line = mask[row];
                for (int x=0; x<line.Length;)
                {
                    if (line[x]=='.') { x++; continue; }
                    int start = x;
                    char shade = line[x++];
                    while (x < line.Length && line[x] == shade) x++;
                    Panel(parent,"Pixel",centerX+(start-line.Length*.5f)*pixel,
                        centerY+(row-mask.Length*.5f)*pixel,(x-start)*pixel,pixel,
                        shade == '+' ? Color.Lerp(color,Color.white,.63f) : color);
                }
            }
        }

        private static void RelicIcon(Transform box, BossRelicId id)
        {
            switch (id)
            {
                case BossRelicId.WardenHeart:
                    Glyph(box,95,46,7,Coral,".......",".##.##.","#+####+","#######",".#####.","..###..","...#...");
                    break;
                case BossRelicId.RiftAmplifier:
                    Glyph(box,95,46,7,Violet,"...+...","..+++..",".+.#.+.","+.###.+",".#.#.#.","..###..","...#...");
                    break;
                case BossRelicId.WindstepPrism:
                    Glyph(box,95,46,7,Mint,"......+",".++++++","..####.",".....#.","#####..","..##...",".##....");
                    break;
                case BossRelicId.RiftReach:
                    Glyph(box,95,46,7,Gold,"...+...","..+++..",".+#.#+.","+#.#.#+","...#...","...#...","...#...");
                    break;
                default:
                    Glyph(box,95,46,7,new Color32(249,110,147,255),".+++++.","+#####.","+#...#.","+#.+.#.","+#...#.","+#####.",".......");
                    break;
            }
        }

        private void BuildReport()
        {
            report = (RectTransform)resultTitle.transform.parent;
            report.anchorMin = report.anchorMax = report.pivot = Vector2.one*.5f;
            report.anchoredPosition = Vector2.zero;
            report.sizeDelta = new Vector2(1096,780);
            report.GetComponent<Image>().color = new Color32(13,23,38,252);
            resultStripe = Panel(report,"Top",0,0,1096,6,Coral);

            // The crest, summary and actions share the same 48-unit margin.
            Panel(report,"Crest",48,44,106,106,Slate);
            Glyph(report,101,97,8,Gold,"....+....","...+++...","..+.#.+..",".+.###.+.","+.#####.+",".#.###.#.","..#.#.#..","...###...","....#....");
            Style(resultTitle,180,30,576,77,52,Color.white);
            Style(resultStats,182,106,552,44,24,Mist);
            locationLabel = Label(report,"Location",740,41,308,46,24,Mint,TextAlignmentOptions.MidlineRight);
            playerRank = Label(report,"Rank",740,92,308,42,21,Gold,TextAlignmentOptions.MidlineRight);
            var main = Panel(report,"Run",48,179,1000,142,Slate);
            for (int i=0; i<4; i++)
            {
                float col = i*250;
                if (i>0) Panel(main.transform,"Divider",col,26,2,90,Track);
                metricLabels[i] = Label(main.transform,"Metric",col+8,15,234,37,20,Mist,TextAlignmentOptions.Center);
                metricValues[i] = Label(main.transform,"Value",col+8,51,234,72,48,
                    i == 3 ? Gold : Color.white,TextAlignmentOptions.Center);
                float left = 48 + i%2*528, top = 338 + i/2*49;
                metricLabels[4+i] = Label(report,"Label",left,top,343,39,19,Mist);
                metricValues[4+i] = Label(report,"Amount",left+343,top,129,39,23,
                    i==3 ? Mint : Color.white,TextAlignmentOptions.MidlineRight);
            }
            Panel(report,"Rule",48,447,1000,2,Track);
            relicHeading = Label(report,"Relics",48,462,1000,43,21,Gold);
            recordNote = Label(report,"HistoryNotice",480,462,568,43,17,Mist,TextAlignmentOptions.MidlineRight);
            for (int i=0; i<relicNames.Length; ++i)
            {
                var cell = Panel(report,"Relic",48+203*i,516,188,119,Slate);
                relicTiles[i] = cell.gameObject.AddComponent<CanvasGroup>();
                RelicIcon(cell.transform,BossRelicCatalog.AllIds[i]);
                relicNames[i] = Label(cell.transform,"Name",9,72,170,44,17,Color.white,TextAlignmentOptions.Center);
                relicNames[i].textWrappingMode = TextWrappingModes.Normal;
            }
            ReportButton(retryButton,48,622,true);
            ReportButton(resultsMenuButton,690,358,false);
        }

        private static void ReportButton(Button button,float x,float width,bool primary)
        {
            Place(button.GetComponent<RectTransform>(),x,667,width,72);
            Style(button.GetComponentInChildren<TMP_Text>(true),10,0,width-20,72,24,
                primary ? Ink : Color.white,TextAlignmentOptions.Center);
            button.transform.SetAsLastSibling();
        }

        private void RefreshResults(GameState state)
        {
            if (report == null) BuildReport();
            var size = ((RectTransform)resultsScreen.transform).rect.size;
            if (size.x > 0 && size.y > 0)
                report.localScale = Vector3.one * Mathf.Min(1f,Mathf.Min(size.x/1136f,size.y/820f));
            bool ru = Localization.CurrentLanguage == Localization.Russian;
            var tracker = flow.Record;
            var progress = warrior.Progression;
            string hero = HeroClassInfo.DisplayName(warrior.Class);
            bool won = state == GameState.Victory;
            resultTitle.text = Localization.T(won ? "results.victory" : "results.defeat");
            resultTitle.color = resultStripe.color = won ? Mint : Coral;
            resultStats.text = ru ? $"{hero}    /    УРОВЕНЬ {progress.CurrentLevel}" :
                $"{hero}    /    LEVEL {progress.CurrentLevel}";
            string world = Localization.T("dimension."+flow.DimensionName.ToLowerInvariant());
            locationLabel.text = $"{world}    /    {flow.RoomInLocation} · {flow.RoomsInLocation}";
            playerRank.text = Localization.T("results.rift_rank")+"  "+progress.MetaRank;
            for (int i=0;i<metricLabels.Length;i++) metricLabels[i].text = ru ? MetricRu[i] : MetricEn[i];
            int secs = Mathf.FloorToInt(flow.RunTime);
            metricValues[0].text = flow.RoomDepth.ToString();
            metricValues[1].text = secs>=3600 ? $"{secs/3600}:{secs/60%60:00}:{secs%60:00}" : $"{secs/60:00}:{secs%60:00}";
            metricValues[2].text = tracker.Bosses.ToString();
            metricValues[3].text = tracker.BestCritical > 0 ? Mathf.Max(.1f,tracker.BestCritical).ToString("0.#") : "—";
            metricValues[4].text = tracker.Kills.ToString();
            metricValues[5].text = (tracker.EarlierStrikes + warrior.AttackCount).ToString();
            metricValues[6].text = tracker.RisksCleared.ToString();
            metricValues[7].text = "+" + progress.RunMetaExperience;
            recordNote.text = tracker.IncompleteHistory ?
                (ru ? "Часть данных до обновления недоступна" : "Some earlier run data is unavailable") : "";
            relicHeading.text = (ru ? "НАЙДЕННЫЕ РЕЛИКВИИ" : "RELICS FOUND") + $"    {tracker.RelicCount} / {relicNames.Length}";
            recordNote = Label(report,"HistoryNotice",480,462,568,43,17,Mist,TextAlignmentOptions.MidlineRight);
            for (int i=0; i<relicNames.Length; ++i)
            {
                var id = BossRelicCatalog.AllIds[i];
                bool found = tracker.Found(id);
                relicNames[i].text = found ? Localization.T(RelicLocalizationKey(id)+".title") : "—";
                relicTiles[i].alpha = found ? 1f : .28f;
            }
            Debug.Log($"RUN RESULT depth={flow.RoomDepth} time={secs} bosses={tracker.Bosses} kills={tracker.Kills} crit={tracker.BestCritical:0.##} relics={tracker.RelicCount} risks={tracker.RisksCleared} strikes={metricValues[5].text}");
        }
    }
}
