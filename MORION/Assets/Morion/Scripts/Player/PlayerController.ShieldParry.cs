using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // GEAR_SHIELDPARRY: the shield she wears now matters to the parry. With one on her arm, raising for a parry opens
    // the window a little wider (more for a finer shield) and a few warm sparks flick off the shield's face, so the
    // gear choice reads in the fight. The wider window changes the fight, so it runs in play (MonsterAI.AutoRuns) or
    // when a test asks; the sparks always show. Numbers: HeroineMotionProfile.ShieldParry*.
    public partial class PlayerController
    {
        internal static bool ShieldParryLiveForTest;
        internal static bool ShieldParryLive => MonsterAI.AutoRuns || ShieldParryLiveForTest;
        public int ShieldParries { get; private set; }
        public float LastParryWindow { get; private set; }

        // Rule: extra window (s) for a shield of `rarity` (-1 = no shield).
        public static float ShieldParryBonus(bool enabled, int rarity, float baseSec, float perRarity, float max)
        {
            if (!enabled || rarity < 0) return 0f;
            return Mathf.Clamp(Mathf.Max(0f, baseSec) + Mathf.Max(0f, perRarity) * rarity, 0f, Mathf.Max(0f, max));
        }

        int WornShieldRarity()
        {
            var it = State != null ? State.GetEquipped(ItemSlot.Shield) : null;
            return it != null && it.Data != null ? (int)it.Data.Rarity : -1;
        }

        Transform _shieldMesh;
        Transform ShieldMesh()
        {
            if (_shieldMesh == null)
                foreach (var t in GetComponentsInChildren<Transform>(true))
                    if (t.name == "EquipShieldHD") { _shieldMesh = t; break; }
            return _shieldMesh;
        }

        partial void ShieldParry(HeroineMotionProfile P, ref float window)
        {
            int rarity = WornShieldRarity();
            float bonus = ShieldParryBonus(P.ShieldParryEnabled, rarity, P.ShieldParryBase, P.ShieldParryPerRarity, P.ShieldParryMax);
            if (bonus <= 0f) return;
            if (ShieldParryLive) window += bonus;
            ShieldParries++;
            try
            {
                var sm = ShieldMesh();
                var hf = HitFeedback.Instance;
                if (hf != null && sm != null && sm.gameObject.activeInHierarchy && P.ShieldParrySparks > 0)
                    hf.Burst(sm.position, P.ShieldParrySparks, P.ShieldParryColor);
            }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        internal int ShieldRarityForTest => WornShieldRarity();
        internal void OpenParryForTest() => OpenParry(MP);
    }
}
