using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // COMBAT_BARRIERBURST: when a blow uses her barrier up, the shell does not just shatter: it bursts outward and
    // shoves the creatures close around her away (a knockback slide, so they skid, raise dust and can bump into
    // others), with a ring of the barrier's colour on the ground. No damage; it buys her a breath. The boss is only
    // nudged. Changes a fight, so it runs in play (MonsterAI.AutoRuns) or when a test asks.
    // Numbers: HitFeelData.BarrierBurst*.
    public partial class Combatant
    {
        internal static bool BarrierBurstLiveForTest;
        static bool BarrierBurstLive => MonsterAI.AutoRuns || BarrierBurstLiveForTest;
        public static int BarrierBursts { get; private set; }
        public static int LastBurstPushed { get; private set; }

        // Rule: shove speed for a creature `dist` from her (full at her side, falling to `edge` share at the radius).
        public static float BurstSpeed(float dist, float radius, float speed, float edge, bool boss, float bossShare)
        {
            if (radius <= 0f || dist > radius) return 0f;
            float k = Mathf.Lerp(1f, Mathf.Clamp01(edge), Mathf.Clamp01(dist / radius));
            return Mathf.Max(0f, speed) * k * (boss ? Mathf.Clamp01(bossShare) : 1f);
        }

        partial void BarrierBurst()
        {
            if (!IsPlayer || !BarrierBurstLive) return;
            BurstFrom(transform.position, Feel);
        }

        // Shove the creatures around `center` outward; returns how many were shoved.
        internal static int BurstFrom(Vector3 center, HitFeelData F)
        {
            if (F == null || !F.BarrierBurstEnabled) return 0;
            int n = 0;
            float r = Mathf.Max(0.1f, F.BarrierBurstRadius);
            foreach (var col in Physics.OverlapSphere(center + Vector3.up * 0.5f, r))
            {
                var o = col.GetComponentInParent<Combatant>();
                if (o == null || o.IsPlayer || o.IsDead) continue;
                Vector3 to = o.transform.position - center; to.y = 0f;
                if (o._burstAt == Time.frameCount) continue;   // several colliders, one creature
                float dist = to.magnitude;
                var ai = o.GetComponent<MonsterAI>();
                float sp = BurstSpeed(dist, r, F.BarrierBurstSpeed, F.BarrierBurstEdge, ai != null && ai.Heavy, F.BarrierBurstBossShare);
                if (sp <= 0f) continue;
                o._burstAt = Time.frameCount;
                Vector3 dir = dist > 0.01f ? to / dist : Vector3.forward;
                o._sliding = false;   // a fresh slide, so it can bump what it runs into
                o._knockVelocity = dir * sp;
                n++;
            }
            BarrierBursts++; LastBurstPushed = n;
            try
            {
                if (F.BarrierBurstRing > 0f) CombatFx.Ring(center, F.BarrierColor, F.BarrierBurstRing);
                var hf = HitFeedback.Instance;
                if (hf != null && F.BarrierBurstShake > 0f) hf.ShakeCamera(F.BarrierBurstShake);
            }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop a hit
            return n;
        }

        int _burstAt = -1;
    }
}
