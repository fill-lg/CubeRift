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
        private TMP_Text riskHeader, riskCost, riskPrize, riskToggle, riskSafe;
        private readonly UnityEngine.UI.Image[] chargeCells = new UnityEngine.UI.Image[RunRecord.MaxCharge];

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
            riskHeader = Label(box,"Title",78,10,242,35,22,Violet);
            riskPrize = Label(box,"Reward",310,11,101,32,20,Gold,TextAlignmentOptions.MidlineRight);
            for (int i=0; i<chargeCells.Length; ++i)
                chargeCells[i] = Panel(box,"Charge"+i,24+78*i,52,73,6,Track);
            riskCost = Label(box,"Risk",24,65,388,30,20,Color.white);
            riskToggle = Label(box,"Switch",24,101,388,29,20,Mint);
            riskSafe = Label(box,"Safe",24,133,388,27,18,Mist);
            riskPanel.gameObject.SetActive(false);
        }

        private void RefreshRisk(bool ru)
        {
            bool active = flow.RiskActive;
            bool visible = flow.CanChooseRisk || active;
            riskPanel.gameObject.SetActive(visible);
            if (!visible) return;

            var record = flow.Record;
            int tier = record.NextRisk;
            bool signed = active || flow.RiskQueued;
            var panel = riskPanel.rectTransform;
            panel.sizeDelta = new Vector2(432, active ? 107 : 172);
            float screenWidth = ((RectTransform)panel.parent).rect.width;
            panel.anchoredPosition = new Vector2(-28,screenWidth < 1440 && eventCard.gameObject.activeSelf ? -139 : -28);
            riskHeader.text = (signed ? (ru ? "РАЗЛОМ" : "RIFT") : (ru ? "РИСК" : "RISK")) + $"  {20*tier}%";
            riskPrize.text = ru ? $"+{record.RiskGold} зол." : $"+{record.RiskGold} gold";
            for (int i=0; i<chargeCells.Length; ++i)
                chargeCells[i].color = i >= tier ? Track : i < record.Charge || signed ? Violet : Gold;
            riskCost.text = tier switch
            {
                1 => ru ? $"Урон врагов  +{RunRecord.RiskDamagePercent}%" : $"Enemy damage  +{RunRecord.RiskDamagePercent}%",
                2 => ru ? "Щиты врагов  25% HP  /  30 с" : "Foes gain a 25% HP shield for 30s",
                3 => ru ? "Удар под ноги через 1,65 с" : "Floor marks strike after 1.65s",
                4 => ru ? "Полосы бьют вдоль и поперёк" : "Dodge lengthwise and crosswise lines",
                _ => ru ? "Щиты врагов, крест и метка" : "Shields, crossing lines and marks"
            };
            riskToggle.enabled = riskSafe.enabled = !active;
            if (active) return;
            string key = PlayControls.Name(PlayKey.Risk);
            riskToggle.text = signed
                ? (ru ? $"[{key}] Отменить до перехода" : $"[{key}] Cancel before leaving")
                : (ru ? $"[{key}] Принять риск на один бой" : $"[{key}] Take risk for one fight");
            riskSafe.text = ru ? $"Пройти мимо    ·    шкала {20*record.SafeCharge}%"
                               : $"Skip risk    ·    charge {20*record.SafeCharge}%";
        }

        private RectTransform report;
        private TMP_Text locationLabel, relicHeading, playerRank, recordNote;
        private readonly TMP_Text[] metricLabels = new TMP_Text[8], metricValues = new TMP_Text[8];
        private const int RelicsPerPage = 6;
        private readonly TMP_Text[] relicNames = new TMP_Text[RelicsPerPage];
        private readonly UnityEngine.UI.Image[] relicImages = new UnityEngine.UI.Image[RelicsPerPage];
        private readonly UnityEngine.UI.Image[] rarityLines = new UnityEngine.UI.Image[RelicsPerPage];
        private readonly CanvasGroup[] relicTiles = new CanvasGroup[RelicsPerPage];
        private readonly System.Collections.Generic.List<BossRelicId> relicOrder = new System.Collections.Generic.List<BossRelicId>();
        private int reportPage;
        private TMP_Text relicPage;
        private Image resultStripe;
        private static readonly string[] MetricRu = { "ГЛУБИНА", "ВРЕМЯ", "БОССЫ", "ЛУЧШИЙ КРИТ",
            "ПОБЕЖДЕНО ВРАГОВ", "УДАРЫ", "НЕСТАБИЛЬНЫЕ КОМНАТЫ", "ОПЫТ РАНГА ЗА ЗАБЕГ" };
        private static readonly string[] MetricEn = { "DEPTH", "TIME", "BOSSES", "BEST CRIT",
            "FOES DEFEATED", "STRIKES", "UNSTABLE ROOMS", "RANK XP THIS RUN" };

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

        private void PagingButton(float x, int delta)
        {
            string key = delta < 0 ? "EarlierRelics" : "LaterRelics";
            var target = Panel(report,key,x,569,56,46,Slate);
            target.raycastTarget = true;
            var button = target.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = target;
            button.onClick.AddListener(() => ShowRelicPage(reportPage + delta));
            Label(target.transform,"Arrow",0,0,56,46,27,Mint,TextAlignmentOptions.Center).text = delta < 0 ? "<" : ">";
        }

        private void ShowRelicPage(int index)
        {
            int pages = (relicOrder.Count+RelicsPerPage-1)/RelicsPerPage;
            reportPage = (index+pages)%pages;
            relicPage.text = $"{reportPage+1} / {pages}";
            for (int i=0; i<RelicsPerPage; i++)
            {
                int spot = reportPage*RelicsPerPage+i;
                relicTiles[i].gameObject.SetActive(spot<relicOrder.Count);
                if (spot>=relicOrder.Count) continue;
                var id = relicOrder[spot];
                bool found = flow.Record.Found(id);
                relicNames[i].text = Localization.T(RelicLocalizationKey(id)+".title");
                relicImages[i].sprite = Illustrations.Relic(id);
                rarityLines[i].color = RelicTint(BossRelicCatalog.Rarity(id));
                relicTiles[i].alpha = found ? 1f : .45f;
            }
            if (RunSaveSystem.IsQaIsolated) Debug.Log($"RELIC PAGE index={reportPage+1} of={pages} first={relicOrder[reportPage*RelicsPerPage]}");
        }

        private void BuildReport()
        {
            report = (RectTransform)resultTitle.transform.parent;
            report.anchorMin = report.anchorMax = report.pivot = Vector2.one*.5f;
            report.anchoredPosition = Vector2.zero;
            report.sizeDelta = new Vector2(1096,890);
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
            Panel(report,"Rule",48,557,1000,2,Track);
            BuildRankReport();
            relicHeading = Label(report,"Relics",48,572,371,43,21,Gold);
            recordNote = Label(report,"HistoryNotice",425,572,369,43,17,Mist,TextAlignmentOptions.Center);
            PagingButton(832,-1);
            relicPage = Label(report,"Page",888,569,104,46,21,Color.white,TextAlignmentOptions.Center);
            PagingButton(992,1);
            const float gutter = 12f;
            float cellWidth = (1000f + gutter) / relicNames.Length - gutter;
            for (int i=0; i<relicNames.Length; ++i)
            {
                var cell = Panel(report,"Relic",48+(cellWidth+gutter)*i,626,cellWidth,119,Slate);
                relicTiles[i] = cell.gameObject.AddComponent<CanvasGroup>();
                relicImages[i] = Panel(cell.transform,"Icon",0,0,cellWidth,58,Color.white);
                rarityLines[i] = Panel(cell.transform,"Grade",0,58,cellWidth,4,Mist);
                relicNames[i] = Label(cell.transform,"Name",6,68,cellWidth-12,47,17,Color.white,TextAlignmentOptions.Center);
                relicNames[i].textWrappingMode = TextWrappingModes.Normal;
            }
            ReportButton(retryButton,48,622,true);
            ReportButton(resultsMenuButton,690,358,false);
        }

        private static void ReportButton(Button button,float x,float width,bool primary)
        {
            Place(button.GetComponent<RectTransform>(),x,777,width,72);
            Style(button.GetComponentInChildren<TMP_Text>(true),10,0,width-20,72,24,
                primary ? Ink : Color.white,TextAlignmentOptions.Center);
            button.transform.SetAsLastSibling();
        }

        private void RefreshResults(GameState state)
        {
            if (report == null) BuildReport();
            var size = ((RectTransform)resultsScreen.transform).rect.size;
            if (size.x > 0 && size.y > 0)
                report.localScale = Vector3.one * Mathf.Min(1f,Mathf.Min(size.x/1136f,size.y/930f));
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
            RefreshRankReport(progress,ru);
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
            int sparks = HeroMetaProgression.RunSparks(tracker.RunId);
            recordNote.color = tracker.IncompleteHistory ? Mist : Violet;
            recordNote.text = tracker.IncompleteHistory ?
                (ru ? "Часть данных до обновления недоступна" : "Some earlier run data is unavailable") :
                sparks == 0 ? "" : (ru ? "ИСКРЫ ЗА ЗАБЕГ  +" : "SPARKS THIS RUN  +") + sparks;
            relicHeading.text = (ru ? "НАЙДЕННЫЕ РЕЛИКВИИ" : "RELICS FOUND") + $"    {tracker.RelicCount} / {BossRelicCatalog.AllIds.Count}";
            relicOrder.Clear();
            foreach (var id in BossRelicCatalog.AllIds) if (tracker.Found(id)) relicOrder.Add(id);
            foreach (var id in BossRelicCatalog.AllIds) if (!tracker.Found(id)) relicOrder.Add(id);
            ShowRelicPage(reportPage);
            Debug.Log($"RUN RESULT depth={flow.RoomDepth} time={secs} bosses={tracker.Bosses} kills={tracker.Kills} crit={tracker.BestCritical:0.##} relics={tracker.RelicCount} risks={tracker.RisksCleared} strikes={metricValues[5].text}");
        }
    }
}
