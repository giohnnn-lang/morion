using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Systems
{
    public static class RainBodyTests
    {
        // LOOK_RAINBODY: rules (the hit area grows with the top's size and the middle share; whole splashes come from a
        // running fraction, capped at once, none when dry). Live on the heroine alone (counted away from any creature):
        // none when dry; in full rain about rate x her top's area a second; each splash sits on the top of her body
        // within its middle share. No heroine or body splashes off: that part is reported, not judged.
        [AddonSelfTest]
        static IEnumerator RainBodyTest(List<string> results)
        {
            const float eps = 1e-3f;
            bool rule = Mathf.Abs(RainSplash.RainBodyArea(0.3f, 0.3f, 0.6f) - 0.1296f) < eps
                        && Mathf.Abs(RainSplash.RainBodyArea(0.5f, 0.5f, 1f) - 1f) < eps
                        && RainSplash.RainBodyArea(0.5f, 0.5f, 0f) < eps;
            float debt = 0f;
            rule &= RainSplash.RainBodyTake(ref debt, 30f, 0.1f, 1f, 1f, 3) == 3 && debt < eps;
            debt = 0f;
            rule &= RainSplash.RainBodyTake(ref debt, 30f, 0.1f, 1f, 1f, 2) == 2 && debt < eps;
            debt = 0f;
            rule &= RainSplash.RainBodyTake(ref debt, 30f, 0.1f, 1f, 0.01f, 3) == 0 && Mathf.Abs(debt - 0.03f) < eps;
            debt = 0f;
            rule &= RainSplash.RainBodyTake(ref debt, 30f, 0.1f, 0f, 1f, 3) == 0 && debt < eps;

            var L = UiSkin.Look;
            Combatant hero = null;
            foreach (var c in Object.FindObjectsByType<Combatant>(FindObjectsSortMode.None)) if (c.IsPlayer && !c.IsDead) { hero = c; break; }
            Collider col = hero != null ? hero.GetComponent<Collider>() : null;
            if (L == null || !L.RainBodyEnabled || !L.RainSplashEnabled || hero == null || col == null || !col.enabled)
            {
                results.Add($"LOOK_RAINBODY rule={rule} live=(not judged: no heroine/collider or off) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            if (RainSplash.Instance == null) new GameObject("RainSplash").AddComponent<RainSplash>();
            yield return null;
            var rs = RainSplash.Instance;
            if (rs == null) { results.Add($"LOOK_RAINBODY rule={rule} missing system FAIL"); yield break; }

            rs.PlayerForTest(hero.transform);
            Vector3 away = hero.transform.position + new Vector3(0f, 0f, 5000f);   // no creature near: her alone
            rs.BodiesResetForTest();
            for (int i = 0; i < 120; i++) rs.BodiesForTest(1f / 60f, 0f, away);
            bool dry = rs.BodySplashes == 0;

            var b = col.bounds;
            float area = RainSplash.RainBodyArea(b.extents.x, b.extents.z, L.RainBodyTopShare);
            float want = L.RainBodyRate * area * 2f;
            rs.BodiesResetForTest();
            bool onTop = true; int seen = 0;
            for (int i = 0; i < 120; i++)
            {
                int n0 = rs.BodySplashes;
                rs.BodiesForTest(1f / 60f, 1f, away);
                if (rs.BodySplashes > n0)
                {
                    seen++;
                    var p = rs.LastBodySplash;
                    float s = Mathf.Clamp01(L.RainBodyTopShare);
                    onTop &= Mathf.Abs(p.y - b.max.y) < 0.05f
                             && Mathf.Abs(p.x - b.center.x) <= b.extents.x * s + 0.05f
                             && Mathf.Abs(p.z - b.center.z) <= b.extents.z * s + 0.05f;
                }
            }
            int got = rs.BodySplashes;
            bool rate = Mathf.Abs(got - want) <= Mathf.Max(1.5f, want * 0.1f);
            bool top = seen == 0 ? want < 1f : onTop;
            rs.BodiesResetForTest();
            bool ok = rule && dry && rate && top;
            results.Add($"LOOK_RAINBODY rule={rule} dry={dry} rate={rate}({got}/{want:0.0} in 2s) top={top} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
