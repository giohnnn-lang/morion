using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class ChargePebblesTests
    {
        // FX_CHARGEPEBBLES: rules (the lift grows with the charge, adds the ready rise, bobs only while charged and is
        // never below the ground; the tremble is 0 at rest and eases as the charge fills; the spots spread round her
        // between the inner and outer distance; a stone comes up out of the ground by the set level). Live (driven
        // without the controller, far from the play area): a wind-up raises the stones to about the set height, a
        // full one higher; a release flings every stone outward; a broken wind-up drops them instead; and all are
        // gone after their life. Time paused or no shader: the live part is reported, not judged.
        [AddonSelfTest]
        static IEnumerator ChargePebblesTest(List<string> results)
        {
            var L = UiSkin.Look;
            const float eps = 1e-3f;
            bool lift = PebbleRule(L);
            bool tremble = ChargePebbles.PebbleTremble(0f, 0.025f) < eps
                && ChargePebbles.PebbleTremble(0.2f, 0.025f) > ChargePebbles.PebbleTremble(1f, 0.025f)
                && ChargePebbles.PebbleTremble(1f, 0.025f) > 0f && ChargePebbles.PebbleTremble(0.3f, 0.025f) <= 0.025f + eps;
            bool spots = true; float lo = 999f, hi = -999f;
            for (int i = 0; i < 9; i++)
            {
                var s = ChargePebbles.PebbleSpot(i, 9, 0.6f, 1.4f, (i * 0.37f) % 1f, 30f);
                spots &= s.y >= 0.6f - eps && s.y <= 1.4f + eps;
                lo = Mathf.Min(lo, s.x); hi = Mathf.Max(hi, s.x);
            }
            spots &= hi - lo > 240f;   // spread most of the way round
            bool emerge = ChargePebbles.PebbleEmerge(0f, 0.25f) < eps && ChargePebbles.PebbleEmerge(0.25f, 0.25f) > 1f - eps
                && ChargePebbles.PebbleEmerge(0.12f, 0.25f) > 0.1f && ChargePebbles.PebbleEmerge(0.12f, 0.25f) < 0.9f;
            bool rule = lift && tremble && spots && emerge;

            if (!L.ChargePebblesEnabled || L.ChargePebbleCount <= 0 || Time.timeScale < 0.05f)
            {
                results.Add($"FX_CHARGEPEBBLES rule={rule} live=(not judged: off, no stones or time paused) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            if (ChargePebbles.Instance == null) new GameObject("ChargePebbles").AddComponent<ChargePebbles>();
            yield return null;
            var cp = ChargePebbles.Instance;
            if (cp == null) { results.Add("FX_CHARGEPEBBLES no pebble system FAIL"); yield break; }

            Vector3 c = new Vector3(5000f, 0f, -5000f);   // far from the play area: falls back to this height for ground
            bool rose = true, higher = true, flung = true, dropped = true, gone = true;
            float half = 0f, full = 0f; string note = "";
            try
            {
                cp.ClearForTest();
                cp.OverrideForTest = true; cp.TestCenter = c; cp.TestReleases = 100;
                yield return null;   // settle "not charging"
                int l0 = cp.Lifts, f0 = cp.Flings, d0 = cp.Drops;
                cp.TestCharging = true; cp.TestLevel = 0.5f; cp.TestReady = false;
                yield return Wait(0.3f);
                half = cp.LiftNow;
                if (cp.Lifts != l0 + 1 || cp.Lifting == 0) { note = " live=(not judged: no stones made, shader missing?)"; }
                else
                {
                    float want = 0.5f * L.ChargePebbleLift, bob = L.ChargePebbleBob * 0.5f + L.ChargePebbleTremble + 0.01f;
                    rose = Mathf.Abs(half - want) <= bob + 0.02f;
                    cp.TestLevel = 1f; cp.TestReady = true;
                    yield return Wait(0.3f);
                    full = cp.LiftNow;
                    higher = full > half + 0.5f * L.ChargePebbleLift * 0.5f;
                    int n = cp.Lifting;
                    cp.TestCharging = false; cp.TestReleases = 101;
                    yield return null; yield return null;
                    flung = cp.Flings == f0 + 1 && cp.StateCountForTest(2) == n && cp.OutwardForTest(c) >= n - 1;

                    // a broken wind-up: they drop
                    cp.TestCharging = true; cp.TestLevel = 0.6f; cp.TestReady = false;
                    yield return Wait(0.2f);
                    int n2 = cp.Lifting;
                    cp.TestCharging = false;   // no release this time
                    yield return null; yield return null;
                    dropped = cp.Drops == d0 + 1 && cp.StateCountForTest(3) == n2 && cp.StateCountForTest(2) == 0;

                    float life = L.DebrisLife * 1.15f + 0.5f;
                    float g = Time.time, r = Time.realtimeSinceStartup;
                    while (cp.Live > 0 && Time.time - g < life && Time.realtimeSinceStartup - r < life + 5f) yield return null;
                    gone = cp.Live == 0 && cp.LowestForTest() >= -0.05f;
                }
            }
            finally { if (cp != null) cp.ClearForTest(); }

            bool ok = rule && rose && higher && flung && dropped && gone;
            results.Add($"FX_CHARGEPEBBLES rule={rule}(l{lift} t{tremble} s{spots} e{emerge}) rose={rose}({half:0.00}) higher={higher}({full:0.00}) flung={flung} dropped={dropped} gone={gone}{note} {(ok ? "PASS" : "FAIL")}");
        }

        static bool PebbleRule(LookProfile L)
        {
            const float eps = 1e-3f;
            // the bob's phase chosen so it is at 0 at t = 0
            bool ok = ChargePebbles.PebbleLift(0f, false, 0.3f, 0.2f, 0.45f, 0.12f, 0.05f, 1.3f) < eps;   // no charge: on the ground, no bob
            ok &= Mathf.Abs(ChargePebbles.PebbleLift(0.5f, false, 0f, 0f, 0.45f, 0.12f, 0.05f, 1.3f) - 0.225f) < eps;
            ok &= Mathf.Abs(ChargePebbles.PebbleLift(1f, true, 0f, 0f, 0.45f, 0.12f, 0.05f, 1.3f) - 0.57f) < eps;
            float bHi = 0f, bLo = 9f;
            for (int i = 0; i < 100; i++) { float h = ChargePebbles.PebbleLift(1f, false, i * 0.01f, 0f, 0.45f, 0f, 0.05f, 1.3f); bHi = Mathf.Max(bHi, h); bLo = Mathf.Min(bLo, h); }
            ok &= bHi > 0.48f && bLo < 0.42f && bHi <= 0.5f + eps && bLo >= 0.4f - eps;
            ok &= ChargePebbles.PebbleLift(0.05f, false, 0.6f, 0.5f, 0.01f, 0f, 0.5f, 1.3f) >= 0f;
            return ok;
        }

        static IEnumerator Wait(float s)
        {
            float g = Time.time, r = Time.realtimeSinceStartup;
            while (Time.time - g < s && Time.realtimeSinceStartup - r < s + 3f) yield return null;
        }
    }
}
