using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CubeRift
{
    public sealed partial class HudController
    {
        private TMP_Text rankXp, rankGoal, reportReward, reportPerk, reportGoal, reportNext;
        private Image reportXp;
        private readonly Image[] rankPips = new Image[HeroMetaProgression.MaxRank];

        private void BuildRankPips(Transform parent, float x, float y)
        {
            for (int i = 0; i < rankPips.Length; ++i)
            {
                var gem = Panel(parent, "Tier" + (i + 1), x + i * 25, y, 13, 13, Track);
                gem.rectTransform.localRotation = Quaternion.Euler(0, 0, -45);
                rankPips[i] = gem;
            }
        }

        private static string NextTarget(HeroMetaSnapshot profile, bool ru)
        {
            if (profile.Rank == HeroMetaProgression.MaxRank)
                return ru ? "ВСЕ 4 БОНУСА АКТИВНЫ" : "ALL 4 PERKS ACTIVE";
            int left = profile.NextRankExperience - profile.Experience;
            return ru ? $"ДО РАНГА {profile.Rank + 1} ЕЩЁ {left} XP" :
                $"{left} XP TO RANK {profile.Rank + 1}";
        }

        private static string Perks(HeroClass hero, bool ru)
        {
            var stats = HeroMetaProgression.GetModifiers(hero);
            string damage = Mathf.RoundToInt((stats.DamageMultiplier - 1f) * 100).ToString();
            string speed = Mathf.RoundToInt((stats.MoveMultiplier - 1f) * 100).ToString();
            string vitality = stats.RangeBonus > 0 ? $"+{stats.RangeBonus:0} " + (ru ? "М" : "M") :
                $"+{stats.MaximumHealthBonus:0} HP";
            string cd = stats.AbilityCooldownReduction.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            return ru ? $"+{damage}% УРОНА   ·   {vitality}   ·   -{cd.Replace('.', ',')} С ОТКАТА   ·   +{speed}% СКОРОСТИ" :
                $"+{damage}% DMG   ·   {vitality}   ·   -{cd} S COOLDOWN   ·   +{speed}% SPEED";
        }

        private void RefreshMeta(HeroClass hero)
        {
            HeroMetaSnapshot p = HeroMetaProgression.Snapshot(hero);
            bool ru = Localization.CurrentLanguage == Localization.Russian;
            bool max = p.Rank == HeroMetaProgression.MaxRank;
            rankProgress.text = Localization.T("results.rift_rank") + "  " + p.Rank;
            for (int i = 0; i < rankPips.Length; i++)
                rankPips[i].color = i < p.Rank ? Gold : Track;
            rankXp.text = max ? (ru ? "МАКСИМУМ" : "MAX RANK") : $"{p.Experience} / {p.NextRankExperience}";
            classMetaFill.fillAmount = p.ExperienceRatio;
            rankGoal.text = NextTarget(p, ru);
            if (!max) rankGoal.text += "    ·    " + PerkName(hero, p.Rank + 1);
            classMetaText.text = max ? Perks(hero, ru) : PerkDescription(hero, p.Rank + 1);
        }

        private void BuildRankReport()
        {
            var strip = Panel(report, "ClassGrowth", 48, 446, 1000, 102, Slate).transform;
            Panel(strip, "Color", 0, 0, 5, 102, Gold);
            reportReward = Label(strip, "Reward", 23, 12, 518, 37, 21, Gold);
            reportPerk = Label(strip, "Perk", 23, 51, 518, 35, 19, Color.white);
            reportGoal = Label(strip, "Goal", 557, 10, 419, 32, 19, Mint, TextAlignmentOptions.MidlineRight);
            reportNext = Label(strip, "Next", 557, 42, 419, 30, 18, Mist, TextAlignmentOptions.MidlineRight);
            Panel(strip, "Track", 557, 78, 419, 7, Track);
            reportXp = Panel(strip, "Xp", 557, 78, 419, 7, Mint);
        }

        private void RefreshRankReport(HeroProgression run, bool ru)
        {
            var hero = warrior.Class;
            var p = HeroMetaProgression.Snapshot(hero);
            bool improved = run.StartingRank > 0 && p.Rank > run.StartingRank;
            bool max = p.Rank == HeroMetaProgression.MaxRank;
            string rank = improved ? $"{p.Rank}   (+{p.Rank - run.StartingRank})" : p.Rank.ToString();
            playerRank.text = Localization.T("results.rift_rank") + "  " + rank;
            reportGoal.text = NextTarget(p, ru);
            reportNext.text = max ? (ru ? "МАКСИМАЛЬНЫЙ РАНГ" : "MAX RANK") :
                $"{p.Experience} / {p.NextRankExperience}    ·    " + PerkName(hero, p.Rank + 1);
            reportXp.rectTransform.sizeDelta = new Vector2(419 * p.ExperienceRatio, 7);
            if (improved)
            {
                reportReward.text = (ru ? "ОТКРЫТО    ·    " : "UNLOCKED    ·    ") + PerkName(hero, p.Rank);
                reportPerk.text = PerkDescription(hero, p.Rank);
            }
            else if (!max)
            {
                reportReward.text = ru ? $"БОНУС РАНГА {p.Rank + 1}" : $"RANK {p.Rank + 1} REWARD";
                reportPerk.text = PerkDescription(hero, p.Rank + 1);
            }
            else
            {
                reportReward.text = ru ? "ПОСТОЯННЫЕ БОНУСЫ" : "PERMANENT PERKS";
                reportPerk.text = Perks(hero, ru);
            }
            if (RunSaveSystem.IsQaIsolated)
                Debug.Log($"RANK REPORT hero={hero} from={run.StartingRank} to={p.Rank} earned={run.RunMetaExperience} left={p.NextRankExperience-p.Experience} unlocked={improved}");
        }
    }
}
