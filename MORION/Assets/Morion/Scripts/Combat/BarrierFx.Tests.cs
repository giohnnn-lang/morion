using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class BarrierFxTests
    {
        // COMBAT_BARRIERHIT: rules (the ripple's band runs from the struck point to the edge of its cap and fades; a
        // ring is lit only near the band; a thrown shard rises then falls). Live under the map, on a stand-in for her
        // with a barrier: a blow the barrier soaks makes a ripple facing the blow (no shatter), the blow that uses it up
        // shatters it (shards thrown, the bubble gone), and a creature's shield makes neither.
        [AddonSelfTest]
        static IEnumerator BarrierHitTest(List<string> results)
        {
            var D = ScriptableObject.CreateInstance<HitFeelData>();
            float rs = D.BarrierRippleSeconds;
            bool band = BarrierFx.BandAt(0f, D) == 0f && Mathf.Abs(BarrierFx.BandAt(rs * 0.5f, D) - 0.5f) < 1e-4f && BarrierFx.BandAt(rs, D) == 1f
                        && BarrierFx.RippleFadeAt(0f, D) == 1f && BarrierFx.RippleFadeAt(rs, D) < 1e-4f;
            bool ring = Mathf.Abs(BarrierFx.RingLight(0.5f, 0.5f, D) - 1f) < 1e-4f && BarrierFx.RingLight(0.5f + D.BarrierRippleWidth, 0.5f, D) == 0f
                        && BarrierFx.RingLight(0.5f + D.BarrierRippleWidth * 0.5f, 0.5f, D) > 0f;
            Vector3 up = BarrierFx.ShardAt(Vector3.zero, new Vector3(1f, 3f, 0f), 9f, 0.2f), down = BarrierFx.ShardAt(Vector3.zero, new Vector3(1f, 3f, 0f), 9f, 1f);
            bool shard = up.y > 0f && down.y < 0f && Mathf.Abs(down.x - 1f) < 1e-4f;
            Object.Destroy(D);
            bool rules = band && ring && shard;
            string ruleText = $"band={band} ring={ring} shard={shard}";

            var hf = HitFeedback.Instance;
            if (hf == null || hf.Data == null || !hf.Data.BarrierFxEnabled)
            {
                results.Add($"COMBAT_BARRIERHIT {ruleText} (live skipped: off or no feel data) {(rules ? "PASS" : "FAIL")}");
                yield break;
            }
            var ult = Morion.Player.UltimateStrike.Instance;
            float keepGauge = ult != null ? ult.Gauge : 0f;
            var her = new GameObject("BarrierTestHer");
            her.transform.position = new Vector3(756f, -470f, 748f);
            var bubble = new GameObject("BarrierBubble");
            bubble.transform.SetParent(her.transform, false);
            var mob = new GameObject("BarrierTestCreature");
            mob.transform.position = new Vector3(758f, -470f, 746f);
            bool ripple = false, facing = false, noShatter = false, shattered = false, shards = false, bubbleGone = false, creatureNone = false;
            BarrierFx fx = null;
            try
            {
                var c = her.AddComponent<Combatant>();
                c.IsPlayer = true;
                c.Init(100f, 0f);
                c.Shield = 50f;
                int r0 = BarrierFx.Ripples, s0 = BarrierFx.Shatters;
                c.TakeDamage(10f, Vector3.right, 0f);   // struck from the west
                fx = BarrierFx.Last;
                ripple = BarrierFx.Ripples == r0 + 1 && fx != null && !fx.IsShatter && c.ShieldBlows == 1;
                facing = fx != null && Vector3.Dot(fx.transform.forward, Vector3.left) > 0.95f;
                noShatter = BarrierFx.Shatters == s0 && c.HP >= 99.99f;
                if (fx != null) Object.Destroy(fx.gameObject);
                c.TakeDamage(c.Shield, Vector3.right, 0f);   // uses it up exactly
                fx = BarrierFx.Last;
                shattered = BarrierFx.Shatters == s0 + 1 && fx != null && fx.IsShatter && c.ShieldBreaks == 1 && c.Shield == 0f && c.HP >= 99.99f;
                shards = fx != null && fx.ShardCount == Mathf.Clamp(hf.Data.BarrierShards, 0, 48);
                yield return null;
                bubbleGone = bubble == null;

                var m = mob.AddComponent<Combatant>();
                m.Init(100f, 0f);
                m.Shield = 5f;
                int r1 = BarrierFx.Ripples, s1 = BarrierFx.Shatters;
                m.TakeDamage(10f, Vector3.right, 0f);
                creatureNone = BarrierFx.Ripples == r1 && BarrierFx.Shatters == s1 && m.ShieldBlows == 0;
            }
            finally
            {
                if (fx != null) Object.Destroy(fx.gameObject);
                Object.Destroy(her);
                Object.Destroy(mob);
                if (ult != null) ult.SetGaugeForTest(keepGauge);
            }
            bool ok = rules && ripple && facing && noShatter && shattered && shards && bubbleGone && creatureNone;
            results.Add($"COMBAT_BARRIERHIT {ruleText} ripple={ripple} facing={facing} noShatter={noShatter} shattered={shattered} shards={shards} bubbleGone={bubbleGone} creatureNone={creatureNone} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
