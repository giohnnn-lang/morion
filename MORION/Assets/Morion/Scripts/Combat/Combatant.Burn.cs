using UnityEngine;

namespace Morion.Combat
{
    // COMBAT_BURN: what the last hit took (a burn ticks a share of it), and burn damage itself: it lowers HP quietly
    // (no hit stop, flinch, combo or ultimate gauge like a real hit) and never takes the last point.
    public partial class Combatant
    {
        public float LastDamage { get; private set; }

        public static float BurnLeft(float dmg, float hp) => Mathf.Max(0f, Mathf.Min(dmg, hp - 1f));

        public float TakeBurn(float dmg)
        {
            if (IsDead || dmg <= 0f) return 0f;
            float d = BurnLeft(dmg, HP);
            HP -= d;
            return d;
        }
    }
}
