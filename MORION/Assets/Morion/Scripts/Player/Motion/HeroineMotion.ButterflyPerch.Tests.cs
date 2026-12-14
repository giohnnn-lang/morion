using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class ButterflyPerchTests
    {
        // HMOTION_BUTTERFLYPERCH: rules (a butterfly is picked only shown, calm and in reach, nearest first; she asks
        // only standing still past the delay, off guard and past the cooldown; she lets it go when she moves, guards,
        // falls, stretches, taps her toe or its time is up). Live, held at day: she asks one to land on her right
        // shoulder; it glides in and sits right on the spot, does not flee from her though she is close, and she turns
        // her head to look at it; let go, it leaves her and flies off and her look eases away. No heroine, no butterfly
        // in reach or she moved meanwhile: the live parts are reported, not judged.
        [AddonSelfTest]
        static IEnumerator ButterflyPerchTest(List<string> results)
        {
            bool rule = Mathf.Abs(Butterflies.PerchScore(3f, 7f, 1f, false) - 3f) < 1e-6f
                        && Butterflies.PerchScore(8f, 7f, 1f, false) == float.MaxValue
                        && Butterflies.PerchScore(3f, 7f, 0.2f, false) == float.MaxValue
                        && Butterflies.PerchScore(3f, 7f, 1f, true) == float.MaxValue
                        && HeroineMotion.PerchDue(true, 7f, 6f, 0f, 0.15f, 100f, 0f, 45f)
                        && !HeroineMotion.PerchDue(true, 5f, 6f, 0f, 0.15f, 100f, 0f, 45f)
                        && !HeroineMotion.PerchDue(true, 7f, 6f, 0.5f, 0.15f, 100f, 0f, 45f)
                        && !HeroineMotion.PerchDue(true, 7f, 6f, 0f, 0.15f, 100f, 80f, 45f)
                        && !HeroineMotion.PerchDue(false, 7f, 6f, 0f, 0.15f, 100f, 0f, 45f)
                        && !HeroineMotion.PerchLetGo(true, 0f, 0.15f, false, 0f, 0f, 3f)
                        && HeroineMotion.PerchLetGo(false, 0f, 0.15f, false, 0f, 0f, 3f)
                        && HeroineMotion.PerchLetGo(true, 0.5f, 0.15f, false, 0f, 0f, 3f)
                        && HeroineMotion.PerchLetGo(true, 0f, 0.15f, true, 0f, 0f, 3f)
                        && HeroineMotion.PerchLetGo(true, 0f, 0.15f, false, 0.5f, 0f, 3f)
                        && HeroineMotion.PerchLetGo(true, 0f, 0.15f, false, 0f, 0.6f, 3f)
                        && HeroineMotion.PerchLetGo(true, 0f, 0.15f, false, 0f, 0f, 0f);

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            var b = Butterflies.Instance;
            var motes = AmbientMotes.Instance;
            var D = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            if (m == null || b == null || motes == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.PerchEnabled
                || !D.ButterfliesEnabled || !D.ButterflyPerchEnabled || D.ButterflyCount == 0 || Time.timeScale < 0.05f)
            {
                results.Add($"HMOTION_BUTTERFLYPERCH no heroine/butterflies, perch off or time paused (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            motes.PreviewNight(0f);
            bool asked = false, sat = false, noFlee = false, onSpot = false, looked = false, left = false, eased = false;
            string note = "";
            try
            {
                float r0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - r0 < 1.2f) yield return null;
                m.PerchClearForTest();
                asked = m.PerchAskForTest(false, 1f);
                if (!asked) { results.Add($"HMOTION_BUTTERFLYPERCH no butterfly in reach (live not judged) shown={b.ActiveCount} rule={rule} {(rule ? "PASS" : "FAIL")}"); yield break; }
                var f = b.PerchedFly;
                float wait = D.ButterflyPerchReach / Mathf.Max(0.05f, D.ButterflyPerchGlide) + 2f;
                float g0 = Time.time; r0 = Time.realtimeSinceStartup;
                while (!b.PerchSat && m.ButterflyPerching && Time.time - g0 < wait && Time.realtimeSinceStartup - r0 < wait + 6f) yield return null;
                if (!m.ButterflyPerching) { results.Add($"HMOTION_BUTTERFLYPERCH she moved or it was startled before it landed (live not judged) rule={rule} {(rule ? "PASS" : "FAIL")}"); yield break; }
                sat = b.PerchSat;
                g0 = Time.time; r0 = Time.realtimeSinceStartup;
                float ease = Mathf.Max(0.05f, m.Profile.PerchEase);
                while (sat && m.ButterflyPerching && Time.time - g0 < ease + 0.3f && Time.realtimeSinceStartup - r0 < ease + 4f) yield return null;
                if (!m.ButterflyPerching) { results.Add($"HMOTION_BUTTERFLYPERCH she let it go early (moved, stretched or tapped; live not judged) rule={rule} {(rule ? "PASS" : "FAIL")}"); yield break; }
                noFlee = f != null && !f.Fleeing && b.PerchedFly == f;
                onSpot = f != null && Vector3.Distance(f.Pos, m.PerchPointForTest()) < 0.03f;
                looked = m.ButterflyPerchLookNow > 0.9f;
                note = f != null ? $"dist={Vector3.Distance(f.Pos, m.PerchPointForTest()):0.000}" : "gone";

                Vector3 p0 = f != null ? f.Pos : Vector3.zero;
                m.PerchLetGoForTest();
                g0 = Time.time; r0 = Time.realtimeSinceStartup;
                while (Time.time - g0 < ease + 0.4f && Time.realtimeSinceStartup - r0 < ease + 4f) yield return null;
                left = f != null && !f.Perched && b.PerchedFly == null && Vector3.Distance(f.Pos, p0) > 0.3f;
                eased = m.ButterflyPerchLookNow < 1e-3f && !m.ButterflyPerching;
            }
            finally { m.PerchClearForTest(); b.PerchClearForTest(); motes.PreviewNight(null); }
            bool ok = rule && asked && sat && noFlee && onSpot && looked && left && eased;
            results.Add($"HMOTION_BUTTERFLYPERCH rule={rule} sat={sat} noFlee={noFlee} onSpot={onSpot} ({note}) looked={looked} left={left} eased={eased} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
