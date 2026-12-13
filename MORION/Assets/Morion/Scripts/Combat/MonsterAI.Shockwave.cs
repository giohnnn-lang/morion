using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // BOSS_SHOCKWAVE: once the boss has enraged, each slam landing also sends ShockWaves rings racing out from the
    // slam's edge (Combat/Shockwave). She jumps or dodges them. Numbers: CreatureMotionProfile.Shock*.
    public partial class MonsterAI
    {
        public int ShockVolleys { get; private set; }

        public static bool ShockDue(CreatureMotionProfile M, bool enraged) => M != null && M.ShockEnabled && M.ShockWaves > 0 && (enraged || !M.ShockOnlyEnraged);

        void SendShockwaves(CreatureMotionProfile M, Vector3 at)
        {
            if (!ShockDue(M, Enraged)) return;
            ShockVolleys++;
            var victim = _target != null ? _target.GetComponent<Combatant>() : null;
            float dmg = (Data != null ? Data.Attack : 8f) * AttackMul * Mathf.Max(0f, M.ShockDamageMul);
            for (int i = 0; i < M.ShockWaves; i++)
                Shockwave.Spawn(at, M, M.SlamRadius, dmg, victim, Shockwave.WaveDelay(i, M.ShockGap));
        }
    }
}
