using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CubeRift
{
    public sealed partial class HudController
    {
        private RectTransform chestCard;
        private CanvasGroup chestGroup;
        private TMP_Text chestTitle, chestAmount, chestTotal;
        private int chestAward, chestBalance;
        private float chestShownAt;
        private bool chestRussian;

        private void BuildChestCard()
        {
            chestCard = Panel(hudScreen.transform,"ChestReward",0,0,508,108,Ink).rectTransform;
            chestCard.anchorMin = chestCard.anchorMax = chestCard.pivot = new Vector2(.5f,1f);
            chestGroup = chestCard.gameObject.AddComponent<CanvasGroup>();
            chestGroup.interactable = chestGroup.blocksRaycasts = false;
            Panel(chestCard,"Edge",0,0,5,108,Gold);
            Panel(chestCard,"Seal",20,14,80,80,Slate);
            Glyph(chestCard,60,54,5,Gold,
                ".....+.....","..+.....+..",".+++++++++.","##.......##",
                "##..+.+..##","..+#####+..","+++++++++++","##..#.#..##",
                "##..###..##","##.......##",".#########.");
            chestTitle = Label(chestCard,"Source",120,10,367,32,22,Color.white);
            chestAmount = Label(chestCard,"Award",119,45,213,50,33,Gold);
            chestTotal = Label(chestCard,"Balance",335,48,151,43,21,Mist,TextAlignmentOptions.MidlineRight);
            chestCard.gameObject.SetActive(false);
        }

        internal void ShowChestReward(int award, int balance)
        {
            chestAward = award;
            chestBalance = balance;
            chestShownAt = Time.time;
            SetChestText(Localization.CurrentLanguage == Localization.Russian);
            chestCard.gameObject.SetActive(true);
            RefreshHud();
            AnimateChestCard();
        }

        // Snapshot both numbers at collection so a subsequent purchase can't rewrite the receipt.
        private void SetChestText(bool ru)
        {
            chestRussian = ru;
            chestTitle.text = ru ? "СУНДУК ОТКРЫТ" : "CHEST OPENED";
            chestAmount.text = chestAward == 0 ? (ru ? "КОШЕЛЁК ПОЛОН" : "WALLET FULL")
                : (ru ? $"+{chestAward} ЗОЛОТА" : $"+{chestAward} GOLD");
            chestTotal.text = ru ? $"ИТОГО  {chestBalance}" : $"TOTAL  {chestBalance}";
        }

        private void AnimateChestCard()
        {
            if (!chestCard.gameObject.activeSelf) return;
            float age = Time.time - chestShownAt;
            if (age >= 4f)
            {
                chestCard.gameObject.SetActive(false);
                return;
            }
            // Keep the rune objective and timer in place, even while the player is collecting.
            float top = eventCard.gameObject.activeSelf ? 141f : 28f;
            float enter = GameSettings.Current.ReducedFlashes ? 1f : Mathf.SmoothStep(0f,1f,age/.18f);
            chestCard.anchoredPosition = new Vector2(0,-top-14f*(1f-enter));
            chestGroup.alpha = enter * Mathf.Clamp01((4f-age)/.35f);
        }
    }
}
