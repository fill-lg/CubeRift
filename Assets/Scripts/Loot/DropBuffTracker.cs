using System;
using UnityEngine;

namespace CubeRift
{
    /// <summary>
    /// Tracks temporary buffs granted by instant loot drops. Applied on top of
    /// WarriorController's live stats while active. Multiple instances of the same
    /// buff refresh duration rather than stacking.
    /// </summary>
    public sealed class DropBuffTracker : MonoBehaviour
    {
        private float damageBuffUntil;
        private float speedBuffUntil;
        private float xpBonusUntil;
        private float damageBuffMultiplier = 1f;
        private float speedBuffMultiplier = 1f;
        private float xpBonusMultiplier = 1f;

        public float DamageBuffMultiplier
        {
            get
            {
                if (Time.time > damageBuffUntil) damageBuffMultiplier = 1f;
                return damageBuffMultiplier;
            }
        }

        public float SpeedBuffMultiplier
        {
            get
            {
                if (Time.time > speedBuffUntil) speedBuffMultiplier = 1f;
                return speedBuffMultiplier;
            }
        }

        public float XPBonusMultiplier
        {
            get
            {
                if (Time.time > xpBonusUntil) xpBonusMultiplier = 1f;
                return xpBonusMultiplier;
            }
        }

        public string QaTel() =>
            $"damage_buff_until={damageBuffUntil:0.00} damage_buff_mult={DamageBuffMultiplier:0.00} " +
            $"speed_buff_until={speedBuffUntil:0.00} speed_buff_mult={SpeedBuffMultiplier:0.00} " +
            $"xp_bonus_until={xpBonusUntil:0.00} xp_bonus_mult={XPBonusMultiplier:0.00}";

        public void AddDamageBuff(float multiplier, float duration)
        {
            damageBuffMultiplier = multiplier;
            damageBuffUntil = Time.time + duration;
            Debug.Log($"DROP BUFF: damage_multiplier={multiplier:0.00} duration={duration:0.0}s until={damageBuffUntil:0.00}");
        }

        public void AddSpeedBuff(float multiplier, float duration)
        {
            speedBuffMultiplier = multiplier;
            speedBuffUntil = Time.time + duration;
            Debug.Log($"DROP BUFF: speed_multiplier={multiplier:0.00} duration={duration:0.0}s until={speedBuffUntil:0.00}");
        }

        public void AddXPBonus(float multiplier, float duration)
        {
            xpBonusMultiplier = multiplier;
            xpBonusUntil = Time.time + duration;
            Debug.Log($"DROP BUFF: xp_multiplier={multiplier:0.00} duration={duration:0.0}s until={xpBonusUntil:0.00}");
        }

        public float ConsumeXPBonus()
        {
            float result = XPBonusMultiplier;
            xpBonusMultiplier = 1f;
            xpBonusUntil = 0f;
            return result;
        }

        public void ClearRoom()
        {
            damageBuffUntil = speedBuffUntil = xpBonusUntil = 0f;
            damageBuffMultiplier = 1f;
            speedBuffMultiplier = 1f;
            xpBonusMultiplier = 1f;
        }
    }
}
