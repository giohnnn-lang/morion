using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // COMBAT_RIPOSTESTRIKE: the counter she lands on a creature reeling from her parry (MonsterAI.Riposte) gets a
    // finish of its own on top of the usual counter pop: a bright crescent of light sweeps through the creature
    // along her line of attack, a golden spray of sparks bursts at its chest, the camera jolts the way her blade
    // went, and a ring opens on the ground under it. Look only; the damage is the counter's. Numbers:
    // CreatureMotionProfile.RiposteStrike*.
    public partial class MonsterAI
    {
        public int RiposteStrikes { get; private set; }
        public bool LastRiposteWave { get; private set; }

        // Rule: the direction of the sweep, from her toward the creature on the ground plane (forward if on top).
        public static Vector3 RiposteSweepDir(Vector3 her, Vector3 creature, Vector3 fallback)
        {
            Vector3 d = creature - her; d.y = 0f;
            if (d.sqrMagnitude < 1e-4f) { d = fallback; d.y = 0f; }
            return d.sqrMagnitude < 1e-4f ? Vector3.forward : d.normalized;
        }

        void RiposteStrikeFx()
        {
            var M = Motion;
            if (M == null || !M.RiposteStrikeEnabled) return;
            RiposteStrikes++;
            LastRiposteWave = false;
            try
            {
                Vector3 at = transform.position;
                Vector3 dir = RiposteSweepDir(_target != null ? _target.position : at - transform.forward, at, -transform.forward);
                if (M.RiposteStrikeWave) LastRiposteWave = SlashWave.Spawn(at - dir * Mathf.Max(0f, M.RiposteStrikeWaveBack), dir, M.RiposteStrikeColor) != null;
                var hf = HitFeedback.Instance;
                if (hf != null)
                {
                    if (M.RiposteStrikeSparks > 0) hf.Burst(at + Vector3.up * Mathf.Max(0f, M.RiposteStrikeSparkHeight), M.RiposteStrikeSparks, M.RiposteStrikeColor);
                    if (M.RiposteStrikeKick > 0f) hf.KickCamera(dir, M.RiposteStrikeKick);
                }
                if (M.RiposteStrikeRing > 0f) CombatFx.Ring(at, M.RiposteStrikeColor, M.RiposteStrikeRing);
            }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop play
        }
    }
}
