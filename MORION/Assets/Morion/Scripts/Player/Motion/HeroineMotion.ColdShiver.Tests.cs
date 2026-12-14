using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class ColdShiverTests
    {
        // HMOTION_COLDSHIVER: rules (rain raises the chill but never makes a warm day cold; she shivers only when cold
        // enough, still long enough and off guard; colder means shorter gaps; the bout eases in and out; the 'brr' only
        // in the last part). Live on the heroine with a bout started on a pretend cold, wet night: shoulders go up near
        // the set angle, the chest trembles, the head shakes near the end, and it all settles by itself once the bout is
        // over. No heroine / shiver off / time paused: live part reported, not judged.
        [AddonSelfTest]
        static IEnumerator ColdShiverTest(List<string> results)
        {
            const float eps = 1e-3f;
            bool rule = Mathf.Abs(HeroineMotion.ColdShiverCold(0.5f, 1f, 0.6f) - 0.8f) < eps
                        && Mathf.Abs(HeroineMotion.ColdShiverCold(0f, 1f, 0.6f)) < eps
                        && Mathf.Abs(HeroineMotion.ColdShiverCold(0.9f, 1f, 0.6f) - 1f) < eps
                        && HeroineMotion.ColdShiverDue(true, 0.5f, 0.35f, 5f, 4f, 0f, 0.3f)
                        && !HeroineMotion.ColdShiverDue(true, 0.2f, 0.35f, 5f, 4f, 0f, 0.3f)
                        && !HeroineMotion.ColdShiverDue(true, 0.5f, 0.35f, 2f, 4f, 0f, 0.3f)
                        && !HeroineMotion.ColdShiverDue(true, 0.5f, 0.35f, 5f, 4f, 0.8f, 0.3f)
                        && !HeroineMotion.ColdShiverDue(false, 0.5f, 0.35f, 5f, 4f, 0f, 0.3f)
                        && !HeroineMotion.ColdShiverDue(true, 0f, 0f, 5f, 4f, 0f, 0.3f)
                        && HeroineMotion.ColdShiverGap(10f, 1f, 0.5f) < HeroineMotion.ColdShiverGap(10f, 0f, 0.5f)
                        && Mathf.Abs(HeroineMotion.ColdShiverGap(10f, 0f, 0.5f) - 10f) < eps
                        && Mathf.Abs(HeroineMotion.ColdShiverEnvelope(0f)) < eps && Mathf.Abs(HeroineMotion.ColdShiverEnvelope(1f)) < eps
                        && Mathf.Abs(HeroineMotion.ColdShiverEnvelope(0.5f) - 1f) < eps
                        && Mathf.Abs(HeroineMotion.ColdShiverShakePart(0.5f, 0.3f)) < eps
                        && Mathf.Abs(HeroineMotion.ColdShiverShakePart(0.85f, 0.3f) - 1f) < eps;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || m.Profile == null || !m.Profile.Enabled || !m.Profile.ColdShiverEnabled
                || !m.ColdShiverBonesForTest || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_COLDSHIVER rule={rule} live=(not judged: no heroine, shiver off or time paused) {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var P = m.Profile;
            float sh = 0f, trem = 0f, shake = 0f, shakeEarly = 0f; bool started = false, over = false;
            try
            {
                m.BreathFogNightForTest = 1f; m.BreathFogWetForTest = 1f;
                m.ColdShiverClearForTest();
                int n0 = m.ColdShivers;
                m.ColdShiverStartForTest(1f);
                started = m.ColdShivering && m.ColdShivers == n0 + 1;
                float dur = Mathf.Max(0.3f, P.ColdShiverSeconds), half = dur * (1f - Mathf.Clamp(P.ColdShiverShakeShare, 0.01f, 0.8f));
                float g = Time.time, r = Time.realtimeSinceStartup;
                while (m != null && m.ColdShivering && Time.time - g < dur + 0.5f && Time.realtimeSinceStartup - r < dur + 5f)
                {
                    yield return null;
                    if (m == null) break;
                    sh = Mathf.Max(sh, m.ColdShiverShoulderNow);
                    trem = Mathf.Max(trem, Mathf.Abs(m.ColdShiverTrembleNow));
                    if (Time.time - g < half * 0.9f) shakeEarly = Mathf.Max(shakeEarly, Mathf.Abs(m.ColdShiverShakeNow));
                    else shake = Mathf.Max(shake, Mathf.Abs(m.ColdShiverShakeNow));
                }
                if (m == null) { results.Add($"HMOTION_COLDSHIVER rule={rule} live=(not judged: heroine gone mid-test) {(rule ? "PASS" : "FAIL")}"); yield break; }
                over = !m.ColdShivering;
                yield return null;
                if (m != null) over = over && Mathf.Abs(m.ColdShiverShoulderNow) < eps && Mathf.Abs(m.ColdShiverTrembleNow) < eps;
            }
            finally
            {
                if (m != null) { m.ColdShiverClearForTest(); m.BreathFogClearForTest(); }
            }
            bool Near(float v, float full) => full <= 0.5f || (v > full * 0.8f && v <= full + 1e-3f);
            bool pose = Near(sh, P.ColdShiverShoulderDeg)
                        && (P.ColdShiverTrembleDeg <= 0.3f || trem > P.ColdShiverTrembleDeg * 0.3f)
                        && (P.ColdShiverShakeDeg <= 0.5f || shake > P.ColdShiverShakeDeg * 0.3f)
                        && shakeEarly < eps;
            bool ok = rule && started && pose && over;
            results.Add($"HMOTION_COLDSHIVER rule={rule} started={started} pose={pose}(sh {sh:0.#} trem {trem:0.##} shake {shake:0.#} early {shakeEarly:0.##}) over={over} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
