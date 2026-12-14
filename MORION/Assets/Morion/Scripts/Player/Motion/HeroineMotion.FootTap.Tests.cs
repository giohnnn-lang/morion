using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class FootTapTests
    {
        // HMOTION_FOOTTAP: rules (due only after the wait, calm and on; each tap a hump that tops out mid-tap, none in
        // the rest, the next round starts after it; beats counted across rounds; the weight eases in and out). Live,
        // made to stand long enough: one round makes the set number of taps lifting her toes near the set angle, the
        // rest that follows lifts nothing, and once let go it fades out. No heroine / tap off / time paused / she is
        // down: that part is reported, not judged.
        [AddonSelfTest]
        static IEnumerator FootTapTest(List<string> results)
        {
            const float eps = 1e-3f;
            bool rule = HeroineMotion.FootTapDue(true, 20f, 16f, 0f, 0.05f)
                        && !HeroineMotion.FootTapDue(true, 10f, 16f, 0f, 0.05f)
                        && !HeroineMotion.FootTapDue(true, 20f, 16f, 0.3f, 0.05f)
                        && !HeroineMotion.FootTapDue(false, 20f, 16f, 0f, 0.05f);
            float tap = 1f / 2.2f, period = 4f / 2.2f + 3.5f;
            rule &= Mathf.Abs(HeroineMotion.FootTapLift(tap * 0.5f, 4, 2.2f, 3.5f) - 1f) < eps
                    && HeroineMotion.FootTapLift(0f, 4, 2.2f, 3.5f) < eps
                    && HeroineMotion.FootTapLift(4f / 2.2f + 1f, 4, 2.2f, 3.5f) < eps
                    && Mathf.Abs(HeroineMotion.FootTapLift(period + tap * 0.5f, 4, 2.2f, 3.5f) - 1f) < 0.01f
                    && HeroineMotion.FootTapLift(1f, 0, 2.2f, 3.5f) < eps;
            rule &= HeroineMotion.FootTapBeat(0.1f, 4, 2.2f, 3.5f) == 0
                    && HeroineMotion.FootTapBeat(0.6f, 4, 2.2f, 3.5f) == 1
                    && HeroineMotion.FootTapBeat(1.7f, 4, 2.2f, 3.5f) == 3
                    && HeroineMotion.FootTapBeat(2.5f, 4, 2.2f, 3.5f) == -1
                    && HeroineMotion.FootTapBeat(period + 0.08f, 4, 2.2f, 3.5f) == 4;
            rule &= Mathf.Abs(HeroineMotion.FootTapFade(0f, true, 5f, 0.1f) - 0.5f) < eps
                    && Mathf.Abs(HeroineMotion.FootTapFade(1f, false, 5f, 0.1f) - 0.5f) < eps
                    && HeroineMotion.FootTapFade(0.2f, false, 5f, 1f) < eps;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            var body = ctl != null ? ctl.GetComponent<Combatant>() : null;
            if (m == null || !m.BonesFound || m.Profile == null || !m.Profile.Enabled || !m.Profile.FootTapEnabled
                || m.Profile.FootTapCount <= 0 || Time.timeScale < 0.05f || (body != null && body.IsDead))
            {
                results.Add($"HMOTION_FOOTTAP no heroine/tap off/she is down or time paused (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var P = m.Profile;
            float tapping = P.FootTapCount / Mathf.Max(0.1f, P.FootTapHz);
            float rest = Mathf.Max(0f, P.FootTapRest);

            int taps = -1; float toeMax = 0f, restMax = 0f; bool faded = false, gone = false;
            try
            {
                m.FootTapClearForTest();
                int f0 = m.FootTaps;
                m.FootTapForceForTest = true;
                float g = Time.time, r = Time.realtimeSinceStartup;
                // the round
                while (m != null && Time.time - g < tapping + 0.02f && Time.realtimeSinceStartup - r < tapping + 5f)
                {
                    yield return null;
                    if (m == null) break;
                    toeMax = Mathf.Max(toeMax, m.FootTapToeNow);
                }
                if (m != null) taps = m.FootTaps - f0;
                // the rest (stay clear of both ends)
                float rs = Time.time;
                while (m != null && rest > 0.4f && Time.time - rs < rest - 0.3f && Time.realtimeSinceStartup - r < tapping + rest + 5f)
                {
                    yield return null;
                    if (m == null) break;
                    if (Time.time - rs > 0.1f) restMax = Mathf.Max(restMax, m.FootTapToeNow);
                }
                // let go: fades out
                if (m != null)
                {
                    m.FootTapForceForTest = false;
                    float fg = Time.time, fr = Time.realtimeSinceStartup;
                    float need = 1f / Mathf.Max(0.1f, P.FootTapFadeRate) + 0.2f;
                    // not judged if she really has stood long enough to tap on her own
                    while (m != null && Time.time - fg < need && Time.realtimeSinceStartup - fr < need + 5f) yield return null;
                    faded = m != null && (m.FootTapWeight < eps || m.FootTapWeight > 0.99f);
                }
                gone = m == null;
            }
            finally { if (m != null) m.FootTapClearForTest(); }
            if (gone) { results.Add($"HMOTION_FOOTTAP heroine gone mid-test (live not judged) rule={rule} {(rule ? "PASS" : "FAIL")}"); yield break; }

            // a frame can straddle the round's end: allow one tap either way at the edge
            bool count = taps >= P.FootTapCount - 1 && taps <= P.FootTapCount;
            bool toe = P.FootTapToeDeg <= 0.5f || (toeMax > P.FootTapToeDeg * 0.8f && toeMax <= P.FootTapToeDeg + eps);
            bool quiet = rest <= 0.4f || restMax < eps;
            bool ok = rule && count && toe && quiet && faded;
            results.Add($"HMOTION_FOOTTAP rule={rule} taps={count}({taps}/{P.FootTapCount}) toe={toe}({toeMax:0.0}/{P.FootTapToeDeg:0.0}) rest={quiet}({restMax:0.0}) faded={faded} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
