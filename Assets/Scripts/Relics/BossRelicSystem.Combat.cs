using UnityEngine;

namespace CubeRift
{
    // All charges live in one encounter. They reset at the same boundary as the
    // combat checkpoint, independently of class ranks and permanent modifiers.
    public sealed partial class BossRelicSystem
    {
        private int basics;
        private bool oath, braced, mended;
        private float braceUntil;
        internal bool EchoReady { get; private set; }
        internal bool Has(BossRelicId id) => activeRelics.Contains(id);
        internal int PotionHealing => Has(BossRelicId.Flask) ? 45 : 30;
        internal int KillGold => Has(BossRelicId.TollBell) ? 3 : 0;
        internal int KillXP(int xp) => Has(BossRelicId.Atlas) ? Mathf.RoundToInt(xp*1.2f) : xp;

        internal void ResetEncounter()
        {
            EchoReady = oath = braced = mended = false;
            braceUntil = float.NegativeInfinity;
            basics = 0;
        }

        internal void OnPerfectDodge()
        {
            if (Has(BossRelicId.Echo) && !EchoReady)
            {
                EchoReady = true;
                if (RunSaveSystem.IsQaIsolated) Debug.Log($"ECHO ready class={relicClass}");
            }
            if (Has(BossRelicId.Footwork)) warrior.ShortenCooldowns(1.5f,1.5f);
            if (!mended && Has(BossRelicId.Stitch))
            {
                mended = true;
                warrior.GetComponent<Health>().Heal(10f);
                if (RunSaveSystem.IsQaIsolated) Debug.Log("RELIC STITCH first_dodge=1");
            }
        }

        internal void OnPrimary() => oath = Has(BossRelicId.Oath);
        internal void OnSecondary()
        {
            if (Has(BossRelicId.Relay)) warrior.ShortenCooldowns(2f,0f);
        }

        internal void OnKill()
        {
            if (Has(BossRelicId.Watchspring)) warrior.ShortenCooldowns(1f,0f);
        }

        // Two charges from different relics add their percentages to the same basic attack.
        internal int BasicBonus => (EchoReady ? 50 : 0) + (oath ? 45 : 0) +
            (basics == 0 && Has(BossRelicId.Opener) ? 80 : 0) +
            (basics%3 == 2 && Has(BossRelicId.WarDrum) ? 40 : 0);

        internal float BeginBasicAttack(float damage)
        {
            int bonus = BasicBonus;
            basics++;
            float boosted = damage*(1 + bonus*.01f);
            if (bonus > 0 && RunSaveSystem.IsQaIsolated)
            {
                if (EchoReady) Debug.Log($"ECHO released class={relicClass} base={damage:0.##} damage={boosted:0.##}");
                Debug.Log($"RELIC BASIC index={basics} bonus={bonus} damage={boosted:0.##}");
            }
            EchoReady = oath = false;
            return boosted;
        }

        internal float EnemyHit(float amount, bool melee, float overlapWindow)
        {
            if (!Has(BossRelicId.FirstBrace)) return amount;
            if (braced) return melee && Time.time < braceUntil ? amount*.5f : amount;
            braced = true;
            if (melee) braceUntil = Time.time + overlapWindow;
            if (RunSaveSystem.IsQaIsolated) Debug.Log($"RELIC BRACE blocked={amount*.5f:0.##}");
            return amount*.5f;
        }

        internal float HeroHit(float damage, Health target, EnemyUnit enemy, GameFlow flow, bool critical)
        {
            // Sum situational bonuses once per target. Never mutate the attack that
            // will be reused for another arrow, target or pulse of the same ability.
            int bonus = 0;
            for (int i=0; i<activeRelics.Count; ++i)
            {
                bonus += activeRelics[i] switch
                {
                    BossRelicId.Finisher when 100f*target.Current <= 35f*target.Maximum => 25,
                    BossRelicId.Giantsbane when enemy.IsElite || target.TryGetComponent<BossBrain>(out _) => 18,
                    BossRelicId.Breacher when target.CurrentShield > 0 => 45,
                    BossRelicId.Duel when flow.EnemiesRemaining == 1 => 18,
                    BossRelicId.FullMoon when 5f*flow.PlayerHealth.Current >= 4f*flow.PlayerHealth.Maximum => 14,
                    BossRelicId.Reckoning when flow.PlayerHealth.Current < .5f*flow.PlayerHealth.Maximum => 30,
                    BossRelicId.RiskRune when flow.RiskActive || flow.IsFinalRoom => 20,
                    _ => 0
                };
            }
            float crit = critical ? (Has(BossRelicId.DeepCuts) ? 2f : 1.5f) : 1f;
            if (RunSaveSystem.IsQaIsolated && (bonus > 0 || crit == 2f))
                Debug.Log($"RELIC HIT target={target.name} bonus={bonus} crit={crit:0.##}");
            return damage*(1+bonus*.01f)*crit;
        }
    }
}
